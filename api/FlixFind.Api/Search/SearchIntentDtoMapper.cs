using FlixFind.Ai.Classification;

namespace FlixFind.Api.Search;

/// <summary>Turns the ids in a <see cref="SearchIntent"/> back into slugs, so the client can show and translate chips.</summary>
public static class SearchIntentDtoMapper
{
    public static SearchIntentDto Map(SearchIntent intent, SearchVocabulary vocabulary)
    {
        var c = vocabulary.Classification;

        string[] Single(string field, IReadOnlyList<short> ids) =>
            Slugs(ids, c.SingleChoice[field].Select(e => (e.Id, e.Slug)));
        string[] Slugs(IReadOnlyList<short> ids, IEnumerable<(short Id, string Slug)> entries)
        {
            var map = entries.ToDictionary(e => e.Id, e => e.Slug);
            return ids.Where(map.ContainsKey).Select(id => map[id]).ToArray();
        }

        return new SearchIntentDto(
            intent.Kind,
            [.. intent.OriginCountries],
            [.. intent.ExcludeOriginCountries],
            [.. intent.OriginRegions],
            [.. intent.OriginalLanguages],
            intent.YearMin,
            intent.YearMax,
            intent.MaxRuntimeMinutes,
            intent.MaxSeasons,
            intent.SeriesFinished,
            Single(ClassificationFields.Format, intent.FormatIds),
            Single(ClassificationFields.Audience, intent.AudienceIds),
            Single(ClassificationFields.BasedOn, intent.BasedOnIds),
            Single(ClassificationFields.ProtagonistAge, intent.ProtagonistAgeIds),
            Single(ClassificationFields.Ending, intent.EndingIds),
            Single(ClassificationFields.TimePeriod, intent.TimePeriodIds),
            Slugs(intent.IncludeGenreIds, c.Genres.Select(e => (e.Id, e.Slug))),
            Slugs(intent.ExcludeGenreIds, c.Genres.Select(e => (e.Id, e.Slug))),
            Slugs(intent.IncludeTagIds, c.Tags.Select(e => (e.Id, e.Slug))),
            Slugs(intent.ExcludeTagIds, c.Tags.Select(e => (e.Id, e.Slug))),
            Slugs(intent.ExcludeContentWarningIds, c.Warnings.Select(e => (e.Id, e.Slug))),
            [.. intent.People],
            [.. intent.Events],
            [.. intent.Places],
            [.. intent.Subjects],
            [.. intent.Credits],
            Slugs(intent.StreamingServiceIds, vocabulary.Services.Select(e => (e.Id, e.Slug))),
            intent.MinImdbRating,
            intent.Sort,
            intent.SearchText,
            intent.IsFallback);
    }
}
