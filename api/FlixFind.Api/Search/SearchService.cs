using System.Diagnostics;
using FlixFind.Ai.Embedding;
using FlixFind.Api.Common;
using FlixFind.Api.Titles;
using FlixFind.Data;
using Microsoft.Extensions.Options;
using Pgvector;

namespace FlixFind.Api.Search;

/// <summary>
/// Runs a search: validates the request, reads the text into an intent, finds the titles it names as examples, builds
/// what to rank by, filters, ranks and says why each result fits. Each step lives in its own class; this one only
/// puts them in order. Knows nothing about HTTP; endpoints turn its results into responses.
/// </summary>
public sealed class SearchService(
    FlixFindDbContext db,
    SearchRequestValidator validator,
    SearchIntentParser parser,
    ISearchVocabularyProvider vocabularyProvider,
    ViewerProfileLoader viewer,
    ReferenceTitleResolver referenceResolver,
    IEmbeddingClient embeddings,
    SearchFilter filter,
    SearchRanker ranker,
    WhyService why,
    SearchRunRecorder recorder,
    IOptions<SearchOptions> options,
    ILogger<SearchService> logger)
{
    /// <summary>Validates, then searches. <paramref name="sub"/> is the signed-in person's Cognito sub.</summary>
    public async Task<ServiceResult<SearchResponseDto>> SearchAsync(string sub, SearchRequest request, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var vocabulary = await vocabularyProvider.GetAsync(ct);

        var validated = validator.Validate(request, vocabulary);
        if (validated.Errors is { } errors) return ServiceResult<SearchResponseDto>.Invalid(errors);
        var (text, page, requestCountry, maxAge, notes) = validated.Value!;

        // The notes are also read alone, in step with the whole text, so the tags the person named count for more than their moods.
        var intentTask = parser.ParseAsync(text, ct);
        var noteIntentTask = notes is null ? null : parser.ParseAsync(notes, ct);
        var intent = await intentTask;
        if (noteIntentTask is not null && await noteIntentTask is { IsFallback: false } noteIntent)
            intent = intent with { NoteTagIds = noteIntent.IncludeTagIds };
        var defaults = await viewer.LoadDefaultsAsync(sub, ct);
        var filters = new RequestFilters(request.Kind, maxAge, request.MinEpisodes, request.Subtitles);

        var country = requestCountry ?? vocabulary.FindCountry(defaults.HomeCountry);
        if (intent.StreamingServiceIds.Count > 0 && country is null)
            return ServiceResult<SearchResponseDto>.Invalid("country", "Pick a country to search its streaming services.");

        var references = await referenceResolver.ResolveAsync(request.Kind ?? intent.Kind, intent, ct);
        var relevance = await BuildRelevanceAsync(intent, references, ct);
        var taste = relevance is null ? null : await viewer.LoadTasteAsync(defaults.UserId, ct);

        var titles = await filter.ApplyAsync(new SearchFilterInput(intent, defaults, filters, country, references, relevance is not null), ct);
        var cards = await ranker.RankAsync(titles, intent, relevance, taste, defaults.IncludeSurprises, page, ct);

        var pageSize = options.Value.PageSize;
        var hasMore = cards.Count > pageSize;
        var pageRows = cards.Take(pageSize).ToList();
        var serviceSlugs = country is null
            ? new Dictionary<long, string[]>()
            : await db.LoadServiceSlugsAsync(pageRows.Select(c => c.TitleId).ToArray(), country, ct);

        var intentDto = SearchIntentDtoMapper.Map(intent, vocabulary);
        var referenceDtos = references.Select(r => new ReferenceTitleDto(r.TitleId, r.Title, r.Year)).ToArray();
        var reasons = await why.ExplainAsync(text, intentDto, referenceDtos, taste, pageRows, ct);
        var cardDtos = pageRows
            .Select(c => c.ToDto(serviceSlugs.GetValueOrDefault(c.TitleId, []), reasons.Whys.GetValueOrDefault(c.TitleId)))
            .ToArray();

        await recorder.RecordAsync(new SearchRunData(
            defaults.UserId, country, page, text, Stopwatch.GetElapsedTime(started),
            intentDto, referenceDtos, taste, cardDtos, reasons.ClosestLiked, reasons.Call), ct);

        return ServiceResult<SearchResponseDto>.Ok(new SearchResponseDto(intentDto, referenceDtos, cardDtos, page, hasMore));
    }

    /// <summary>
    /// What to rank by distance to, or null to rank by popularity. Only the relevance sort uses it, so other sorts skip
    /// the embedding call. A failed embedding call is logged and the search carries on with the reference titles alone.
    /// </summary>
    private async Task<Relevance?> BuildRelevanceAsync(SearchIntent intent, List<ResolvedReference> references, CancellationToken ct)
    {
        if (intent.Sort is not (null or SearchSort.Relevance)) return null;

        HalfVector? text = null;
        if (!string.IsNullOrWhiteSpace(intent.SearchText))
        {
            try
            {
                var vectors = await embeddings.EmbedAsync([intent.SearchText], EmbeddingInputType.Query, ct);
                if (vectors.Count > 0) text = new HalfVector(vectors[0].Select(f => (Half)f).ToArray());
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Embedding the search text failed; ranking without it.");
            }
        }

        var referenceVectors = references.Select(r => r.Embedding).ToList();
        return text is null && referenceVectors.Count == 0 ? null : new Relevance(text, referenceVectors);
    }
}
