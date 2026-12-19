using FlixFind.Api.Common;
using FlixFind.Api.FilterOptions;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Search;

/// <summary>A request that passed validation, with its text trimmed and its country and age band resolved.</summary>
public sealed record ValidatedSearch(string Text, int Page, string? Country, short? MaxAge, string? Notes = null);

/// <summary>Checks a search request against the limits and the vocabulary. Needs no database.</summary>
public sealed class SearchRequestValidator(IOptions<SearchOptions> options)
{
    public ServiceResult<ValidatedSearch> Validate(SearchRequest request, SearchVocabulary vocabulary)
    {
        var errors = new Dictionary<string, string[]>();
        var text = request.Text?.Trim();
        if (string.IsNullOrEmpty(text))
            errors["text"] = ["Say what you are looking for."];
        else if (text.Length > options.Value.MaxQueryLength)
            errors["text"] = [$"Use at most {options.Value.MaxQueryLength} characters."];

        var notes = request.Notes?.Trim();
        if (notes is { Length: > 0 } && notes.Length > options.Value.MaxQueryLength)
            errors["notes"] = [$"Use at most {options.Value.MaxQueryLength} characters."];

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

        return errors.Count > 0
            ? ServiceResult<ValidatedSearch>.Invalid(errors)
            : ServiceResult<ValidatedSearch>.Ok(new ValidatedSearch(text!, page, country, maxAge, string.IsNullOrEmpty(notes) ? null : notes));
    }
}
