using System.Diagnostics;
using System.Linq.Expressions;
using FlixFind.Ai.Embedding;
using FlixFind.Api.Account;
using FlixFind.Api.Common;
using FlixFind.Api.FilterOptions;
using FlixFind.Api.Titles;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace FlixFind.Api.Search;

/// <summary>
/// Runs a search: reads the text into an intent, finds the titles it names as examples, builds a query vector, applies
/// the hard filters, ranks what is left and says why each result fits. Knows nothing about HTTP; endpoints turn its results into responses.
/// </summary>
public sealed class SearchService(
    FlixFindDbContext db,
    SearchIntentParser parser,
    ISearchVocabularyProvider vocabularyProvider,
    IEmbeddingClient embeddings,
    WhyService why,
    SearchRunRecorder recorder,
    IOptions<SearchOptions> options,
    ILogger<SearchService> logger)
{
    private sealed record Defaults(
        int UserId, string? HomeCountry, short? MinRating, int? MinVotes, short[] ServiceIds, short[] ExclusionIds,
        Subtitles Subtitles, bool IncludeSeen, bool IncludeWatchlist, bool IncludeSurprises);

    private sealed record Reference(long TitleId, string Title, int? Year, HalfVector Embedding);

    /// <summary>What a search is ranked by distance to: the embedded text, the reference titles, or both.</summary>
    private sealed record Relevance(HalfVector? Text, IReadOnlyList<HalfVector> References);

    /// <summary>The hard filters a request sets itself. They win over the text's intent and over the person's saved defaults.</summary>
    private sealed record RequestFilters(Kind? Kind, short? MaxAge, int? MinEpisodes, Subtitles? Subtitles);

    /// <summary>Validates, then searches. <paramref name="sub"/> is the signed-in person's Cognito sub.</summary>
    public async Task<ServiceResult<SearchResponseDto>> SearchAsync(string sub, SearchRequest request, CancellationToken ct)
    {
        var opts = options.Value;
        var started = Stopwatch.GetTimestamp();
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

        short? maxAge = null;
        if (request.YoungestViewer is { } band)
        {
            var found = FilterLimits.AgeBands.FirstOrDefault(b => b.Slug == band);
            if (found is null) errors["youngestViewer"] = [$"Not a known age band: {band}."];
            else maxAge = (short)found.MinAge;
        }

        if (request.MinEpisodes is { } episodes && !FilterLimits.MinEpisodes.Contains(episodes))
            errors["minEpisodes"] = [$"Pick one of: {string.Join(", ", FilterLimits.MinEpisodes)}."];

        if (errors.Count > 0) return ServiceResult<SearchResponseDto>.Invalid(errors);

        var intent = await parser.ParseAsync(text, ct);
        var defaults = await LoadDefaultsAsync(sub, ct);
        var filters = new RequestFilters(request.Kind, maxAge, request.MinEpisodes, request.Subtitles);

        country ??= vocabulary.FindCountry(defaults.HomeCountry);
        if (intent.StreamingServiceIds.Count > 0 && country is null)
            return ServiceResult<SearchResponseDto>.Invalid("country", "Pick a country to search its streaming services.");

        var references = await ResolveReferencesAsync(request.Kind ?? intent.Kind, intent, ct);
        var relevance = await BuildRelevanceAsync(intent, references, ct);
        var taste = relevance is null ? null : await LoadTasteAsync(defaults.UserId, ct);

        var titles = await FilterAsync(intent, defaults, filters, country, references, relevance is not null, ct);
        var cards = await RankAsync(titles, intent, relevance, taste, defaults.IncludeSurprises, page, ct);

        var hasMore = cards.Count > opts.PageSize;
        var pageRows = cards.Take(opts.PageSize).ToList();
        var serviceSlugs = country is null
            ? new Dictionary<long, string[]>()
            : await db.LoadServiceSlugsAsync(pageRows.Select(c => c.TitleId).ToArray(), country, ct);

        var intentDto = SearchIntentDtoMapper.Map(intent, vocabulary);
        var referenceDtos = references.Select(r => new ReferenceTitleDto(r.TitleId, r.Title, r.Year)).ToArray();
        var reasons = await why.ExplainAsync(text!, intentDto, referenceDtos, taste, pageRows, ct);
        var cardDtos = pageRows
            .Select(c => c.ToDto(serviceSlugs.GetValueOrDefault(c.TitleId, []), reasons.Whys.GetValueOrDefault(c.TitleId)))
            .ToArray();

        await recorder.RecordAsync(new SearchRunData(
            defaults.UserId, country, page, text!, Stopwatch.GetElapsedTime(started),
            intentDto, referenceDtos, taste, cardDtos, reasons.ClosestLiked, reasons.Call), ct);

        return ServiceResult<SearchResponseDto>.Ok(new SearchResponseDto(intentDto, referenceDtos, cardDtos, page, hasMore));
    }

    /// <summary>The person's saved defaults. A person with no account row yet gets one, with no preferences.</summary>
    private async Task<Defaults> LoadDefaultsAsync(string sub, CancellationToken ct)
    {
        var userId = await UserLookup.GetOrCreateUserIdAsync(db, sub, ct);
        var user = await db.Users.AsNoTracking().Where(u => u.UserId == userId)
            .Select(u => new
            {
                u.UserId, u.HomeCountry, u.DefaultMinRating, u.DefaultMinVotes,
                u.Subtitles, u.IncludeSeen, u.IncludeWatchlist, u.IncludeSurprises,
            })
            .SingleAsync(ct);

        var services = await db.UserServices.AsNoTracking().Where(s => s.UserId == user.UserId)
            .Select(s => s.ServiceId).ToArrayAsync(ct);
        var exclusions = await db.UserDefaultExclusions.AsNoTracking().Where(e => e.UserId == user.UserId)
            .Select(e => e.ContentWarningId).ToArrayAsync(ct);
        return new Defaults(user.UserId, user.HomeCountry, user.DefaultMinRating, user.DefaultMinVotes, services, exclusions,
            user.Subtitles, user.IncludeSeen, user.IncludeWatchlist, user.IncludeSurprises);
    }

    /// <summary>
    /// Finds the title each "like X" names: an exact name match first, else a close one (trigram). Prefers the intent's
    /// kind (the request's, else the text's), then the given year, then the most voted. Titles without an embedding are left out.
    /// </summary>
    private async Task<List<Reference>> ResolveReferencesAsync(Kind? kind, SearchIntent intent, CancellationToken ct)
    {
        var opts = options.Value;
        var found = new List<Reference>();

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
                    : new Reference(row.TitleId, row.DisplayTitle, row.ReleaseDate?.Year, row.Embedding!);
            }
        }

        return found;
    }

    /// <summary>
    /// What to rank by distance to, or null to rank by popularity. Only the relevance sort uses it, so other sorts skip
    /// the embedding call. A failed embedding call is logged and the search carries on with the reference titles alone.
    /// </summary>
    private async Task<Relevance?> BuildRelevanceAsync(SearchIntent intent, List<Reference> references, CancellationToken ct)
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

    /// <summary>
    /// The embeddings of the newest titles the person liked, disliked or did not finish, or null when they have liked
    /// nothing yet (taste then has nothing to steer toward). Titles without an embedding are left out.
    /// </summary>
    private async Task<TasteProfile?> LoadTasteAsync(int userId, CancellationToken ct)
    {
        var take = options.Value.MaxTasteTitles;

        async Task<List<(TasteTitle Title, float[] Vector, string[] Countries)>> LoadAsync(Expression<Func<UserTitleReaction, bool>> which, int? limit)
        {
            var query = db.UserTitleReactions.AsNoTracking()
                .Where(r => r.UserId == userId)
                .Where(which)
                .Join(db.Titles.Where(t => t.Embedding != null), r => r.TitleId, t => t.TitleId,
                    (r, t) => new { r.UpdatedAt, t.TitleId, t.DisplayTitle, t.Embedding, t.OriginCountries })
                .OrderByDescending(x => x.UpdatedAt);
            var rows = await (limit is { } n ? query.Take(n) : query)
                .Select(x => new { x.TitleId, x.DisplayTitle, x.Embedding, x.OriginCountries })
                .ToListAsync(ct);
            return [.. rows.Select(x => (new TasteTitle(x.TitleId, x.DisplayTitle), ToFloats(x.Embedding!), x.OriginCountries))];
        }

        static float[][] Vectors(List<(TasteTitle Title, float[] Vector, string[] Countries)> rows) => [.. rows.Select(r => r.Vector)];

        // Favorites always count, however many other titles there are; the cap only trims the rest.
        var favorites = await LoadAsync(r => r.IsFavorite, null);
        var liked = await LoadAsync(r => r.Rating == Rating.Liked && !r.IsFavorite, take);
        if (favorites.Count + liked.Count == 0) return null;
        var signature = await BuildSignatureAsync(favorites, liked, ct);
        return new TasteProfile(
            [.. Vectors(favorites), .. Vectors(liked)],
            Vectors(await LoadAsync(r => r.Rating == Rating.Disliked, take)),
            // A rating says more than "did not finish", so only titles with no rating count here.
            Vectors(await LoadAsync(r => r.DidNotFinish && r.Rating == null, take)),
            Vectors(favorites),
            [.. favorites.Concat(liked).Select(r => r.Title)],
            signature);
    }

    /// <summary>What the favorites and liked titles have in common: shared tags and genres, and the favorites' countries.</summary>
    private async Task<TasteSignature> BuildSignatureAsync(
        List<(TasteTitle Title, float[] Vector, string[] Countries)> favorites,
        List<(TasteTitle Title, float[] Vector, string[] Countries)> liked, CancellationToken ct)
    {
        var opts = options.Value;
        var ids = favorites.Concat(liked).Select(r => r.Title.TitleId).ToArray();
        var tags = (await db.TitleTags.AsNoTracking().Where(x => ids.Contains(x.TitleId))
            .Select(x => new { x.TitleId, x.TagId, x.IsCentral }).ToListAsync(ct))
            .ToLookup(x => x.TitleId, x => (x.TagId, x.IsCentral));
        var genres = (await db.TitleGenres.AsNoTracking().Where(x => ids.Contains(x.TitleId))
            .Select(x => new { x.TitleId, x.GenreId, x.IsCentral }).ToListAsync(ct))
            .ToLookup(x => x.TitleId, x => (x.GenreId, x.IsCentral));

        SignatureTitle Of(bool favorite, (TasteTitle Title, float[] Vector, string[] Countries) row) =>
            new(favorite, [.. tags[row.Title.TitleId]], [.. genres[row.Title.TitleId]], row.Countries);

        return TasteSignature.Build(
            [.. favorites.Select(r => Of(true, r)), .. liked.Select(r => Of(false, r))],
            opts.MaxSignatureTags, opts.MaxSignatureGenres);
    }

    /// <summary>Active, classified titles that satisfy every hard filter. Boosts are not filters, so they are not here.</summary>
    private async Task<IQueryable<Title>> FilterAsync(
        SearchIntent intent, Defaults defaults, RequestFilters filters, string? country, List<Reference> references, bool needsEmbedding, CancellationToken ct)
    {
        var q = db.Titles.AsNoTracking().Where(t => t.IsActive && t.FormatId != null);
        if (needsEmbedding) q = q.Where(t => t.Embedding != null);

        var referenceIds = references.Select(r => r.TitleId).ToArray();
        if (referenceIds.Length > 0) q = q.Where(t => !referenceIds.Contains(t.TitleId));

        var userId = defaults.UserId;

        // Titles the person has rated (liked, okay, disliked) are not recommendations, unless they asked to see them.
        // Did-not-finish titles with no rating stay either way: they may be worth another go, and they steer the ranking away from similar ones.
        if (!defaults.IncludeSeen)
            q = q.Where(t => !db.UserTitleReactions.Any(r =>
                r.UserId == userId && r.TitleId == t.TitleId && r.Rating != null));

        if (!defaults.IncludeWatchlist)
            q = q.Where(t => !db.WatchlistItems.Any(w =>
                w.UserId == userId && w.TitleId == t.TitleId && !w.IsDeleted));

        // "English" means made in English: we have no dubbing data, so a dubbed title cannot be told from a subtitled one.
        // This search's own choice wins over the saved one.
        if ((filters.Subtitles ?? defaults.Subtitles) == Subtitles.English)
            q = q.Where(t => t.OriginalLanguage == "en");

        // What the request sets wins over what the text was understood to mean.
        if ((filters.Kind ?? intent.Kind) is { } kind) q = q.Where(t => t.Kind == kind);

        // Kids are watching: only titles with a usable rating at or under the band's minimum age. The rating is the search
        // country's, else the US one, and a title with no usable rating is left out rather than let through.
        if (filters.MaxAge is { } maxAge)
        {
            var ratingCountry = country ?? "US";
            q = q.Where(t => db.TitleAgeRatings
                .Where(tr => tr.TitleId == t.TitleId)
                .Join(db.AgeRatings, tr => tr.AgeRatingId, r => r.AgeRatingId, (tr, r) => r)
                .Any(r => r.MinAge != null && r.MinAge <= maxAge
                    && (r.Country == ratingCountry
                        || (r.Country == "US" && !db.TitleAgeRatings.Any(x => x.TitleId == t.TitleId
                            && db.AgeRatings.Any(y => y.AgeRatingId == x.AgeRatingId && y.Country == ratingCountry))))));
        }

        // The minimum only means something for series: films pass. A series with no episode count is left out.
        if (filters.MinEpisodes is { } eps) q = q.Where(t => t.Kind == Kind.Movie || t.EpisodeCount >= eps);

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
        var excludeWarnings = intent.ExcludeContentWarningIds.Concat(defaults.ExclusionIds).Distinct().ToArray();
        if (excludeWarnings.Length > 0)
            q = q.Where(t => !db.TitleContentWarnings.Any(w => w.TitleId == t.TitleId && excludeWarnings.Contains(w.ContentWarningId)));

        // Services: what the search names, else what the person saved. Both only mean something in a country.
        if (country is not null)
        {
            var services = intent.StreamingServiceIds.Count > 0 ? intent.StreamingServiceIds.ToArray() : defaults.ServiceIds;
            if (services.Length > 0)
                q = q.Where(t => db.TitleProviders.Any(p => p.TitleId == t.TitleId && p.Country == country && services.Contains(p.ServiceId)));
        }

        var minRating = intent.MinImdbRating ?? defaults.MinRating;
        if (minRating is { } rating)
        {
            var min = (decimal)rating;
            q = q.Where(t => t.ImdbRating >= min);
        }
        if (defaults.MinVotes is { } votes) q = q.Where(t => t.ImdbVotes >= votes);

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
    /// cosine distance (to the text and to the NEAREST reference title) minus the boosts for tags, places, subjects and
    /// IMDb rating; without anything to measure distance to it is the tag, place and subject boosts alone, then
    /// popularity. When the person has taste, the tags and genres their favorites share and a nudge toward titles from other
    /// countries than the favorites' also count, and the best titles by relevance are then re-ranked by it. The other sorts
    /// replace all of this.
    /// </summary>
    private async Task<List<TitleCardRow>> RankAsync(
        IQueryable<Title> titles, SearchIntent intent, Relevance? relevance, TasteProfile? taste, bool surprises, int page, CancellationToken ct)
    {
        var opts = options.Value;
        var tagIds = intent.IncludeTagIds.ToArray();
        var places = intent.Places.ToArray();
        var subjects = intent.Subjects.ToArray();
        var tagBoost = opts.TagBoost;
        var placeBoost = opts.PlaceBoost;
        var subjectBoost = opts.SubjectBoost;
        var ratingBoost = opts.RatingBoost;

        // Central tags count double. Places and subjects count once however many match.
        Expression<Func<Title, double>> boosts = t =>
            0.0
            - tagBoost * (double)db.TitleTags.Where(x => x.TitleId == t.TitleId && tagIds.Contains(x.TagId)).Sum(x => x.IsCentral ? 2 : 1)
            - placeBoost * (t.AboutPlaces.Any(p => places.Contains(p)) ? 1.0 : 0.0)
            - subjectBoost * (t.AboutSubjects.Any(s => subjects.Contains(s)) ? 1.0 : 0.0);

        var parts = new List<Expression<Func<Title, double>>> { boosts };

        // What the titles they love have in common, and a nudge toward titles from elsewhere. These sit in the score
        // (not only the taste re-rank) so they also decide which titles reach the pool that taste re-ranks.
        if (taste is { IsActive: true })
        {
            var common = taste.CommonGround;
            var commonTags = common.TagIds;
            var commonGenres = common.GenreIds;
            var favoriteCountries = common.FavoriteCountries;

            if (commonTags.Length > 0 && opts.TasteTagWeight > 0)
            {
                // Share of the most a title could match (every tag, all central), so the weight is the most it can move.
                var scale = opts.TasteTagWeight / (2.0 * commonTags.Length);
                parts.Add(t => -scale * (double)db.TitleTags.Where(x => x.TitleId == t.TitleId && commonTags.Contains(x.TagId)).Sum(x => x.IsCentral ? 2 : 1));
            }
            if (commonGenres.Length > 0 && opts.TasteGenreWeight > 0)
            {
                var scale = opts.TasteGenreWeight / (2.0 * commonGenres.Length);
                parts.Add(t => -scale * (double)db.TitleGenres.Where(x => x.TitleId == t.TitleId && commonGenres.Contains(x.GenreId)).Sum(x => x.IsCentral ? 2 : 1));
            }
            if (favoriteCountries.Length > 0 && opts.ForeignBoost > 0)
            {
                var foreign = opts.ForeignBoost;
                parts.Add(t => -foreign * (t.OriginCountries.Any(c => favoriteCountries.Contains(c)) ? 0.0 : 1.0));
            }
        }
        var distance = relevance is null
            ? null
            : RelevanceDistance.Build(relevance.Text, relevance.References, opts.TextWeight, opts.ReferenceWeight);
        if (distance is not null)
        {
            parts.Add(distance);
            // Only where distance sets the order: without it, a rating nudge would outrank popularity, the fallback.
            parts.Add(t => -ratingBoost * (double)(t.ImdbRating ?? 0m) / 10.0);
        }

        var ranked = titles.Select(RelevanceDistance.ToScored(RelevanceDistance.Sum(parts)));

        var ordered = intent.Sort switch
        {
            SearchSort.Rating => ranked.OrderByDescending(r => r.Title.ImdbRating ?? 0).ThenByDescending(r => r.Title.ImdbVotes ?? 0),
            SearchSort.Newest => ranked.OrderByDescending(r => r.Title.ReleaseDate ?? DateOnly.MinValue).ThenByDescending(r => r.Title.ImdbVotes ?? 0),
            SearchSort.Popular => ranked.OrderByDescending(r => r.Title.ImdbVotes ?? 0).ThenByDescending(r => r.Title.ImdbRating ?? 0),
            _ => ranked.OrderBy(r => r.Score).ThenByDescending(r => r.Title.ImdbVotes ?? 0),
        };
        var stable = ordered.ThenBy(r => r.Title.TitleId);

        if (taste is { IsActive: true } && distance is not null)
            return await RankByTasteAsync(stable, taste, surprises, page, ct);

        return await stable
            .Skip((page - 1) * opts.PageSize)
            .Take(opts.PageSize + 1)
            .Select(TitleProjections.CardOf<Scored>(r => r.Title))
            .ToListAsync(ct);
    }

    /// <summary>
    /// Takes the best titles by relevance, moves each by how close it is to the person's taste, and reads one page of
    /// the result. Taste is a similarity, so it is scaled and taken off the cosine-distance score like the boosts are.
    /// With surprises on, a few well-rated titles from outside their taste are set aside and mixed into page 1 at fixed
    /// places; the other pages carry on from the regular order, so a surprise never shows twice.
    /// </summary>
    private async Task<List<TitleCardRow>> RankByTasteAsync(
        IOrderedQueryable<Scored> byRelevance, TasteProfile taste, bool surprises, int page, CancellationToken ct)
    {
        var opts = options.Value;

        var pool = (await byRelevance
            .Take(opts.TastePoolSize)
            .Select(r => new { r.Title.TitleId, r.Score, r.Title.ImdbVotes, r.Title.ImdbRating, r.Title.Embedding })
            .ToListAsync(ct))
            .Select(p => new
            {
                p.TitleId,
                p.ImdbVotes,
                p.ImdbRating,
                Closeness = TasteScorer.Closeness(ToFloats(p.Embedding!), taste, opts.DislikePenalty, opts.DidNotFinishPenalty, opts.FavoriteBonus),
                p.Score,
            })
            .ToList();

        var surpriseIds = surprises
            ? SurpriseSelector.Pick(pool.Select(p => new SurpriseCandidate(p.TitleId, p.Closeness, p.ImdbRating, p.ImdbVotes)),
                opts.SurpriseCloseness, opts.SurpriseSlots)
            : [];
        var setAside = surpriseIds.ToHashSet();

        var regular = pool
            .Where(p => !setAside.Contains(p.TitleId))
            .OrderBy(p => p.Score - opts.TasteWeight * p.Closeness)
            .ThenByDescending(p => p.ImdbVotes ?? 0)
            .ThenBy(p => p.TitleId)
            .Select(p => p.TitleId);

        // Page 1 has room for the regular titles around the surprises; later pages continue after them.
        var regularOnFirst = opts.PageSize - surpriseIds.Count;
        IReadOnlyList<long> pageIds = page == 1
            ? SurpriseSelector.Merge([.. regular.Take(regularOnFirst + 1)], surpriseIds, opts.SurpriseFirstPosition, opts.SurpriseSpacing)
            : [.. regular.Skip(regularOnFirst + (page - 2) * opts.PageSize).Take(opts.PageSize + 1)];

        // Only the page's cards are read, in the order just worked out.
        var cards = (await db.Titles.AsNoTracking().Where(t => pageIds.Contains(t.TitleId)).SelectCard().ToListAsync(ct))
            .ToDictionary(c => c.TitleId);
        return [.. pageIds.Select(id => cards[id])];
    }

    internal static float[] ToFloats(HalfVector vector) => [.. vector.ToArray().Select(h => (float)h)];
}
