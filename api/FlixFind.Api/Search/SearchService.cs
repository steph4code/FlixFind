using FlixFind.Ai.Embedding;
using FlixFind.Api.Common;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace FlixFind.Api.Search;

/// <summary>
/// Runs a search: reads the text into an intent, finds the titles it names as examples, builds a query vector, applies
/// the hard filters and ranks what is left. Knows nothing about HTTP; endpoints turn its results into responses.
/// </summary>
public sealed class SearchService(
    FlixFindDbContext db,
    SearchIntentParser parser,
    ISearchVocabularyProvider vocabularyProvider,
    IEmbeddingClient embeddings,
    IOptions<SearchOptions> options,
    ILogger<SearchService> logger)
{
    private sealed record Defaults(
        int UserId, string? HomeCountry, short? MinRating, int? MinVotes, short[] ServiceIds, short[] ExclusionIds);

    private sealed record Reference(long TitleId, string Title, int? Year, float[] Embedding);

    private sealed record CardRow(
        long TitleId, Kind Kind, string Title, int? Year, string? PosterPath, decimal? ImdbRating, int? ImdbVotes, string? Overview);

    /// <summary>Validates, then searches. <paramref name="sub"/> is the signed-in person's Cognito sub, or null for a visitor.</summary>
    public async Task<ServiceResult<SearchResponseDto>> SearchAsync(string? sub, SearchRequest request, CancellationToken ct)
    {
        var opts = options.Value;
        var vocabulary = await vocabularyProvider.GetAsync(ct);

        var errors = new Dictionary<string, string[]>();
        var text = request.Text?.Trim();
        if (string.IsNullOrEmpty(text))
            errors["text"] = ["Say what you are looking for."];
        else if (text.Length > opts.MaxQueryLength)
            errors["text"] = [$"Use at most {opts.MaxQueryLength} characters."];

        var page = request.Page ?? 1;
        if (page < 1) errors["page"] = ["The page must be 1 or more."];

        string? country = null;
        if (!string.IsNullOrWhiteSpace(request.Country))
        {
            country = vocabulary.FindCountry(request.Country);
            if (country is null) errors["country"] = [$"Not a known country code: {request.Country.Trim()}."];
        }

        if (errors.Count > 0) return ServiceResult<SearchResponseDto>.Invalid(errors);

        var intent = await parser.ParseAsync(text, ct);
        var defaults = sub is null ? null : await LoadDefaultsAsync(sub, ct);

        country ??= vocabulary.FindCountry(defaults?.HomeCountry);
        if (intent.StreamingServiceIds.Count > 0 && country is null)
            return ServiceResult<SearchResponseDto>.Invalid("country", "Pick a country to search its streaming services.");

        var references = await ResolveReferencesAsync(intent, ct);
        var queryVector = await BuildQueryVectorAsync(intent, references, ct);

        var titles = await FilterAsync(intent, defaults, country, references, queryVector is not null, ct);
        var cards = await RankAsync(titles, intent, queryVector, page, ct);

        var hasMore = cards.Count > opts.PageSize;
        var pageRows = cards.Take(opts.PageSize).ToList();
        var serviceSlugs = country is null
            ? new Dictionary<long, string[]>()
            : await LoadServiceSlugsAsync(pageRows.Select(c => c.TitleId).ToArray(), country, ct);

        return ServiceResult<SearchResponseDto>.Ok(new SearchResponseDto(
            SearchIntentDtoMapper.Map(intent, vocabulary),
            [.. references.Select(r => new ReferenceTitleDto(r.TitleId, r.Title, r.Year))],
            [.. pageRows.Select(c => new TitleCardDto(
                c.TitleId, c.Kind, c.Title, c.Year, c.PosterPath, c.ImdbRating, c.ImdbVotes, c.Overview,
                serviceSlugs.GetValueOrDefault(c.TitleId, [])))],
            page,
            hasMore));
    }

    private async Task<Defaults?> LoadDefaultsAsync(string sub, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().Where(u => u.CognitoSub == sub)
            .Select(u => new { u.UserId, u.HomeCountry, u.DefaultMinRating, u.DefaultMinVotes })
            .FirstOrDefaultAsync(ct);
        if (user is null) return null;

        var services = await db.UserServices.AsNoTracking().Where(s => s.UserId == user.UserId)
            .Select(s => s.ServiceId).ToArrayAsync(ct);
        var exclusions = await db.UserDefaultExclusions.AsNoTracking().Where(e => e.UserId == user.UserId)
            .Select(e => e.ContentWarningId).ToArrayAsync(ct);
        return new Defaults(user.UserId, user.HomeCountry, user.DefaultMinRating, user.DefaultMinVotes, services, exclusions);
    }

    /// <summary>
    /// Finds the title each "like X" names: an exact name match first, else a close one (trigram). Prefers the intent's
    /// kind, then the given year, then the most voted. Titles without an embedding are left out.
    /// </summary>
    private async Task<List<Reference>> ResolveReferencesAsync(SearchIntent intent, CancellationToken ct)
    {
        var opts = options.Value;
        var found = new List<Reference>();
        var kind = intent.Kind;

        foreach (var reference in intent.ReferenceTitles.Take(opts.MaxReferenceTitles))
        {
            var name = reference.Title.Trim().ToLowerInvariant();
            var year = reference.Year;
            if (name.Length == 0) continue;

            var active = db.Titles.AsNoTracking().Where(t => t.IsActive && t.Embedding != null);

            var exact = active.Where(t => t.DisplayTitle.ToLower() == name || t.OriginalTitle.ToLower() == name);
            var threshold = (float)opts.TrigramThreshold;
            var close = active.Where(t =>
                (EF.Functions.TrigramsAreSimilar(t.DisplayTitle.ToLower(), name) && EF.Functions.TrigramsSimilarity(t.DisplayTitle.ToLower(), name) >= threshold)
                || (EF.Functions.TrigramsAreSimilar(t.OriginalTitle.ToLower(), name) && EF.Functions.TrigramsSimilarity(t.OriginalTitle.ToLower(), name) >= threshold));

            var best = await PickAsync(exact) ?? await PickAsync(close);
            if (best is not null && found.All(f => f.TitleId != best.TitleId)) found.Add(best);

            async Task<Reference?> PickAsync(IQueryable<Title> candidates)
            {
                var row = await candidates
                    .OrderByDescending(t => kind != null && t.Kind == kind)
                    .ThenByDescending(t => year != null && t.ReleaseDate != null && t.ReleaseDate.Value.Year == year)
                    .ThenByDescending(t => t.ImdbVotes ?? 0)
                    .Select(t => new { t.TitleId, t.DisplayTitle, t.ReleaseDate, t.Embedding })
                    .FirstOrDefaultAsync(ct);
                return row is null
                    ? null
                    : new Reference(row.TitleId, row.DisplayTitle, row.ReleaseDate?.Year, ToFloats(row.Embedding!));
            }
        }

        return found;
    }

    /// <summary>
    /// The vector to rank by, or null to rank by popularity. Only the relevance sort uses one, so other sorts skip the
    /// embedding call. A failed embedding call is logged and the search carries on with the reference titles alone.
    /// </summary>
    private async Task<HalfVector?> BuildQueryVectorAsync(SearchIntent intent, List<Reference> references, CancellationToken ct)
    {
        if (intent.Sort is not (null or SearchSort.Relevance)) return null;

        float[]? text = null;
        if (!string.IsNullOrWhiteSpace(intent.SearchText))
        {
            try
            {
                var vectors = await embeddings.EmbedAsync([intent.SearchText], EmbeddingInputType.Query, ct);
                text = vectors.Count > 0 ? vectors[0] : null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Embedding the search text failed; ranking without it.");
            }
        }

        var opts = options.Value;
        var combined = QueryVectorBuilder.Build(text, [.. references.Select(r => r.Embedding)], opts.TextWeight, opts.ReferenceWeight);
        return combined is null ? null : new HalfVector(combined.Select(f => (Half)f).ToArray());
    }

    /// <summary>Active, classified titles that satisfy every hard filter. Boosts are not filters, so they are not here.</summary>
    private async Task<IQueryable<Title>> FilterAsync(
        SearchIntent intent, Defaults? defaults, string? country, List<Reference> references, bool needsEmbedding, CancellationToken ct)
    {
        var q = db.Titles.AsNoTracking().Where(t => t.IsActive && t.FormatId != null);
        if (needsEmbedding) q = q.Where(t => t.Embedding != null);

        var referenceIds = references.Select(r => r.TitleId).ToArray();
        if (referenceIds.Length > 0) q = q.Where(t => !referenceIds.Contains(t.TitleId));

        if (intent.Kind is { } kind) q = q.Where(t => t.Kind == kind);

        // Origin: a country or a region the person named (regions expand to their countries).
        var include = intent.OriginCountries.ToList();
        if (intent.OriginRegions.Count > 0)
        {
            var regions = intent.OriginRegions.ToArray();
            include.AddRange(await db.Countries.AsNoTracking().Where(c => c.Region != null && regions.Contains(c.Region))
                .Select(c => c.Code).ToListAsync(ct));
        }
        var includeCountries = include.Distinct().ToArray();
        if (includeCountries.Length > 0) q = q.Where(t => t.OriginCountries.Any(c => includeCountries.Contains(c)));
        var excludeCountries = intent.ExcludeOriginCountries.ToArray();
        if (excludeCountries.Length > 0) q = q.Where(t => !t.OriginCountries.Any(c => excludeCountries.Contains(c)));

        var languages = intent.OriginalLanguages.ToArray();
        if (languages.Length > 0) q = q.Where(t => languages.Contains(t.OriginalLanguage));

        if (intent.YearMin is { } yearMin)
        {
            var from = new DateOnly(Math.Clamp(yearMin, 1, 9999), 1, 1);
            q = q.Where(t => t.ReleaseDate >= from);
        }
        if (intent.YearMax is { } yearMax)
        {
            var before = new DateOnly(Math.Clamp(yearMax, 1, 9998) + 1, 1, 1);
            q = q.Where(t => t.ReleaseDate < before);
        }
        if (intent.MaxRuntimeMinutes is { } runtime) q = q.Where(t => t.RuntimeMinutes <= runtime);
        if (intent.MaxSeasons is { } seasons) q = q.Where(t => t.SeasonCount <= seasons);

        if (intent.SeriesFinished is { } finished)
        {
            q = finished
                ? q.Where(t => t.Kind == Kind.Tv && (t.IsLimitedSeries || t.Status == Title.Statuses.Ended || t.Status == Title.Statuses.Canceled))
                : q.Where(t => t.Kind == Kind.Tv && !t.IsLimitedSeries && t.Status == Title.Statuses.Ongoing);
        }

        var formats = Nullable(intent.FormatIds);
        if (formats.Length > 0) q = q.Where(t => formats.Contains(t.FormatId));
        var audiences = Nullable(intent.AudienceIds);
        if (audiences.Length > 0) q = q.Where(t => audiences.Contains(t.AudienceId));
        var basedOn = Nullable(intent.BasedOnIds);
        if (basedOn.Length > 0) q = q.Where(t => basedOn.Contains(t.BasedOnId));
        var protagonistAges = Nullable(intent.ProtagonistAgeIds);
        if (protagonistAges.Length > 0) q = q.Where(t => protagonistAges.Contains(t.ProtagonistAgeId));
        var endings = Nullable(intent.EndingIds);
        if (endings.Length > 0) q = q.Where(t => endings.Contains(t.EndingId));
        var timePeriods = Nullable(intent.TimePeriodIds);
        if (timePeriods.Length > 0) q = q.Where(t => timePeriods.Contains(t.TimePeriodId));

        foreach (var genreId in intent.IncludeGenreIds)
            q = q.Where(t => db.TitleGenres.Any(g => g.TitleId == t.TitleId && g.GenreId == genreId));
        var excludeGenres = intent.ExcludeGenreIds.ToArray();
        if (excludeGenres.Length > 0)
            q = q.Where(t => !db.TitleGenres.Any(g => g.TitleId == t.TitleId && excludeGenres.Contains(g.GenreId)));
        var excludeTags = intent.ExcludeTagIds.ToArray();
        if (excludeTags.Length > 0)
            q = q.Where(t => !db.TitleTags.Any(g => g.TitleId == t.TitleId && excludeTags.Contains(g.TagId)));

        // What the person asked to leave out, plus what they leave out by default.
        var excludeWarnings = intent.ExcludeContentWarningIds.Concat(defaults?.ExclusionIds ?? []).Distinct().ToArray();
        if (excludeWarnings.Length > 0)
            q = q.Where(t => !db.TitleContentWarnings.Any(w => w.TitleId == t.TitleId && excludeWarnings.Contains(w.ContentWarningId)));

        // Services: what the search names, else what the person saved. Both only mean something in a country.
        if (country is not null)
        {
            var services = intent.StreamingServiceIds.Count > 0 ? intent.StreamingServiceIds.ToArray() : defaults?.ServiceIds ?? [];
            if (services.Length > 0)
                q = q.Where(t => db.TitleProviders.Any(p => p.TitleId == t.TitleId && p.Country == country && services.Contains(p.ServiceId)));
        }

        var minRating = intent.MinImdbRating ?? defaults?.MinRating;
        if (minRating is { } rating)
        {
            var min = (decimal)rating;
            q = q.Where(t => t.ImdbRating >= min);
        }
        if (defaults?.MinVotes is { } votes) q = q.Where(t => t.ImdbVotes >= votes);

        var people = intent.People.ToArray();
        if (people.Length > 0) q = q.Where(t => t.AboutPeople.Any(p => people.Contains(p)));
        var events = intent.Events.ToArray();
        if (events.Length > 0) q = q.Where(t => t.AboutEvents.Any(e => events.Contains(e)));

        // Every credit named must be on the title.
        foreach (var credit in intent.Credits.Select(c => c.Trim().ToLowerInvariant()).Where(c => c.Length > 0).Distinct())
        {
            var name = credit;
            q = q.Where(t => db.TitleCredits.Any(c => c.TitleId == t.TitleId
                && db.People.Any(p => p.PersonId == c.PersonId && p.Name.ToLower() == name)));
        }

        return q;
    }

    /// <summary>The ids as nullable shorts, so they can be compared with the nullable classification columns.</summary>
    private static short?[] Nullable(IReadOnlyList<short> ids) => [.. ids.Select(i => (short?)i)];

    /// <summary>
    /// Orders the filtered titles and reads one page (plus one row, to know whether another page follows). Relevance is
    /// cosine distance minus the boosts; without a vector it is the boosts alone, then popularity. The other sorts
    /// replace it.
    /// </summary>
    private async Task<List<CardRow>> RankAsync(
        IQueryable<Title> titles, SearchIntent intent, HalfVector? vector, int page, CancellationToken ct)
    {
        var opts = options.Value;
        var tagIds = intent.IncludeTagIds.ToArray();
        var places = intent.Places.ToArray();
        var subjects = intent.Subjects.ToArray();
        var tagBoost = opts.TagBoost;
        var placeBoost = opts.PlaceBoost;
        var subjectBoost = opts.SubjectBoost;

        // Central tags count double. Places and subjects count once however many match.
        var ranked = vector is { } v
            ? titles.Select(t => new { Title = t, Score =
                t.Embedding!.CosineDistance(v)
                - tagBoost * (double)db.TitleTags.Where(x => x.TitleId == t.TitleId && tagIds.Contains(x.TagId)).Sum(x => x.IsCentral ? 2 : 1)
                - placeBoost * (t.AboutPlaces.Any(p => places.Contains(p)) ? 1.0 : 0.0)
                - subjectBoost * (t.AboutSubjects.Any(s => subjects.Contains(s)) ? 1.0 : 0.0) })
            : titles.Select(t => new { Title = t, Score =
                0.0
                - tagBoost * (double)db.TitleTags.Where(x => x.TitleId == t.TitleId && tagIds.Contains(x.TagId)).Sum(x => x.IsCentral ? 2 : 1)
                - placeBoost * (t.AboutPlaces.Any(p => places.Contains(p)) ? 1.0 : 0.0)
                - subjectBoost * (t.AboutSubjects.Any(s => subjects.Contains(s)) ? 1.0 : 0.0) });

        var ordered = intent.Sort switch
        {
            SearchSort.Rating => ranked.OrderByDescending(r => r.Title.ImdbRating ?? 0).ThenByDescending(r => r.Title.ImdbVotes ?? 0),
            SearchSort.Newest => ranked.OrderByDescending(r => r.Title.ReleaseDate ?? DateOnly.MinValue).ThenByDescending(r => r.Title.ImdbVotes ?? 0),
            SearchSort.Popular => ranked.OrderByDescending(r => r.Title.ImdbVotes ?? 0).ThenByDescending(r => r.Title.ImdbRating ?? 0),
            _ => ranked.OrderBy(r => r.Score).ThenByDescending(r => r.Title.ImdbVotes ?? 0),
        };

        return await ordered.ThenBy(r => r.Title.TitleId)
            .Skip((page - 1) * opts.PageSize)
            .Take(opts.PageSize + 1)
            .Select(r => new CardRow(
                r.Title.TitleId, r.Title.Kind, r.Title.DisplayTitle,
                r.Title.ReleaseDate != null ? r.Title.ReleaseDate.Value.Year : (int?)null,
                r.Title.PosterPath, r.Title.ImdbRating, r.Title.ImdbVotes, r.Title.Overview))
            .ToListAsync(ct);
    }

    private async Task<Dictionary<long, string[]>> LoadServiceSlugsAsync(long[] titleIds, string country, CancellationToken ct)
    {
        if (titleIds.Length == 0) return [];

        var rows = await db.TitleProviders.AsNoTracking()
            .Where(p => titleIds.Contains(p.TitleId) && p.Country == country)
            .Join(db.StreamingServices, p => p.ServiceId, s => s.ServiceId, (p, s) => new { p.TitleId, s.Slug, s.SortOrder, s.ServiceId })
            .ToListAsync(ct);

        return rows.GroupBy(r => r.TitleId).ToDictionary(
            g => g.Key,
            g => g.OrderBy(r => r.SortOrder).ThenBy(r => r.ServiceId).Select(r => r.Slug).Distinct().ToArray());
    }

    private static float[] ToFloats(HalfVector vector) => [.. vector.ToArray().Select(h => (float)h)];
}
