using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Api.Search;

/// <summary>The hard filters a request sets itself. They win over the text's intent and over the person's saved defaults.</summary>
public sealed record RequestFilters(Kind? Kind, short? MaxAge, int? MinEpisodes, Subtitles? Subtitles);

/// <summary>Everything a filter pass reads: what was asked, what the person saved, and what was resolved from both.</summary>
public sealed record SearchFilterInput(
    SearchIntent Intent, ViewerDefaults Defaults, RequestFilters Request, string? Country,
    IReadOnlyList<ResolvedReference> References, bool NeedsEmbedding);

/// <summary>
/// Active, classified titles that satisfy every hard filter. Places, subjects and the tags' extra weight are boosts,
/// not filters, so they are not here; tags that were asked for do filter, by needing at least one of them.
/// </summary>
public sealed class SearchFilter(FlixFindDbContext db)
{
    public async Task<IQueryable<Title>> ApplyAsync(SearchFilterInput input, CancellationToken ct)
    {
        var q = db.Titles.AsNoTracking().Where(t => t.IsActive && t.FormatId != null);
        if (input.NeedsEmbedding) q = q.Where(t => t.Embedding != null);

        q = ExcludeKnown(q, input);
        q = FilterAudience(q, input);
        q = await FilterOriginAsync(q, input.Intent, ct);
        q = FilterClassification(q, input.Intent);
        q = FilterAvailability(q, input);
        q = FilterAbout(q, input.Intent);
        return q;
    }

    /// <summary>The reference titles themselves, and what the person has already seen or saved, unless they asked to see it.</summary>
    private IQueryable<Title> ExcludeKnown(IQueryable<Title> q, SearchFilterInput input)
    {
        var referenceIds = input.References.Select(r => r.TitleId).ToArray();
        if (referenceIds.Length > 0) q = q.Where(t => !referenceIds.Contains(t.TitleId));

        var userId = input.Defaults.UserId;

        // Titles the person has rated (liked, okay, disliked) are not recommendations, unless they asked to see them.
        // Did-not-finish titles with no rating stay either way: they may be worth another go, and they steer the ranking away from similar ones.
        if (!input.Defaults.IncludeSeen)
            q = q.Where(t => !db.UserTitleReactions.Any(r =>
                r.UserId == userId && r.TitleId == t.TitleId && r.Rating != null));

        if (!input.Defaults.IncludeWatchlist)
            q = q.Where(t => !db.WatchlistItems.Any(w =>
                w.UserId == userId && w.TitleId == t.TitleId && !w.IsDeleted));

        return q;
    }

    /// <summary>Who is watching and how: kind, subtitles, the youngest viewer's age, episodes and content warnings.</summary>
    private IQueryable<Title> FilterAudience(IQueryable<Title> q, SearchFilterInput input)
    {
        var (intent, defaults, request) = (input.Intent, input.Defaults, input.Request);

        // "English" means made in English: we have no dubbing data, so a dubbed title cannot be told from a subtitled one.
        // This search's own choice wins over the saved one.
        if ((request.Subtitles ?? defaults.Subtitles) == Subtitles.English)
            q = q.Where(t => t.OriginalLanguage == "en");

        // What the request sets wins over what the text was understood to mean.
        if ((request.Kind ?? intent.Kind) is { } kind) q = q.Where(t => t.Kind == kind);

        // Kids are watching: only titles with a usable rating at or under the band's minimum age. The rating is the search
        // country's, else the US one, and a title with no usable rating is left out rather than let through.
        if (request.MaxAge is { } maxAge)
        {
            var ratingCountry = input.Country ?? "US";
            q = q.Where(t => db.TitleAgeRatings
                .Where(tr => tr.TitleId == t.TitleId)
                .Join(db.AgeRatings, tr => tr.AgeRatingId, r => r.AgeRatingId, (tr, r) => r)
                .Any(r => r.MinAge != null && r.MinAge <= maxAge
                    && (r.Country == ratingCountry
                        || (r.Country == "US" && !db.TitleAgeRatings.Any(x => x.TitleId == t.TitleId
                            && db.AgeRatings.Any(y => y.AgeRatingId == x.AgeRatingId && y.Country == ratingCountry))))));
        }

        // The minimum only means something for series: films pass. A series with no episode count is left out.
        if (request.MinEpisodes is { } eps) q = q.Where(t => t.Kind == Kind.Movie || t.EpisodeCount >= eps);

        // What the person asked to leave out, plus what they leave out by default.
        var excludeWarnings = intent.ExcludeContentWarningIds.Concat(defaults.ExclusionIds).Distinct().ToArray();
        if (excludeWarnings.Length > 0)
            q = q.Where(t => !db.TitleContentWarnings.Any(w => w.TitleId == t.TitleId && excludeWarnings.Contains(w.ContentWarningId)));

        return q;
    }

    /// <summary>Where a title was made: a country or a region the person named (regions expand to their countries), and its language.</summary>
    private async Task<IQueryable<Title>> FilterOriginAsync(IQueryable<Title> q, SearchIntent intent, CancellationToken ct)
    {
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

        return q;
    }

    /// <summary>What the title is: its dates, length, state, classification, genres and tags.</summary>
    private IQueryable<Title> FilterClassification(IQueryable<Title> q, SearchIntent intent)
    {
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
        // Tags that were asked for are a filter as well as a boost: a title with none of them is off topic, and a short
        // list is better than one padded with titles that do not fit. One of them is enough; the more a title has, the
        // higher it ranks (see SearchRanker).
        var includeTags = intent.IncludeTagIds.ToArray();
        if (includeTags.Length > 0)
            q = q.Where(t => db.TitleTags.Any(g => g.TitleId == t.TitleId && includeTags.Contains(g.TagId)));
        var excludeTags = intent.ExcludeTagIds.ToArray();
        if (excludeTags.Length > 0)
            q = q.Where(t => !db.TitleTags.Any(g => g.TitleId == t.TitleId && excludeTags.Contains(g.TagId)));

        return q;
    }

    /// <summary>Whether the person can watch it and whether it is good enough: streaming services, rating and votes.</summary>
    private IQueryable<Title> FilterAvailability(IQueryable<Title> q, SearchFilterInput input)
    {
        var (intent, defaults, country) = (input.Intent, input.Defaults, input.Country);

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

        return q;
    }

    /// <summary>What the title is about and who is in it: people, events and credits.</summary>
    private IQueryable<Title> FilterAbout(IQueryable<Title> q, SearchIntent intent)
    {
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
}
