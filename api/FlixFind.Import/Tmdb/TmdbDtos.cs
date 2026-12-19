using System.Text.Json;
using System.Text.Json.Serialization;

namespace FlixFind.Import.Tmdb;

public sealed record TmdbFindResponse(List<TmdbFindItem>? MovieResults, List<TmdbFindItem>? TvResults);

public sealed record TmdbFindItem(int Id);

public sealed record TmdbCountryRef([property: JsonPropertyName("iso_3166_1")] string? Code);

public sealed record TmdbMovie(
    int Id,
    string? Title,
    string? OriginalTitle,
    string? OriginalLanguage,
    string? Overview,
    string? PosterPath,
    string? BackdropPath,
    DateOnly? ReleaseDate,
    string? Status,
    int? Runtime,
    string[]? OriginCountry,
    List<TmdbCountryRef>? ProductionCountries,
    TmdbReleaseDates? ReleaseDates = null,
    TmdbCredits? Credits = null,
    [property: JsonPropertyName("watch/providers")] TmdbTitleProviders? WatchProviders = null);

/// <summary>Movie ratings, sent when the request asks for append_to_response=release_dates.</summary>
public sealed record TmdbReleaseDates(List<TmdbCountryReleases>? Results);

public sealed record TmdbCountryReleases(
    [property: JsonPropertyName("iso_3166_1")] string? Code,
    List<TmdbReleaseDate>? ReleaseDates);

/// <summary>Type is TMDB's release type: 1 premiere, 2 limited theatrical, 3 theatrical, 4 digital, 5 physical, 6 tv.</summary>
public sealed record TmdbReleaseDate(string? Certification, int? Type);

public sealed record TmdbTv(
    int Id,
    string? Name,
    string? OriginalName,
    string? OriginalLanguage,
    string? Overview,
    string? PosterPath,
    string? BackdropPath,
    DateOnly? FirstAirDate,
    DateOnly? LastAirDate,
    string? Status,
    string[]? OriginCountry,
    int? NumberOfSeasons,
    int? NumberOfEpisodes,
    TmdbContentRatings? ContentRatings = null,
    List<TmdbCreator>? CreatedBy = null,
    TmdbCredits? Credits = null,
    [property: JsonPropertyName("watch/providers")] TmdbTitleProviders? WatchProviders = null);

/// <summary>A tv show's creator, from the show itself rather than from credits.</summary>
public sealed record TmdbCreator(int Id, string? Name, string? ProfilePath);

/// <summary>Cast and crew, sent when the request asks for append_to_response=credits.</summary>
public sealed record TmdbCredits(List<TmdbCastMember>? Cast, List<TmdbCrewMember>? Crew);

public sealed record TmdbCastMember(
    int Id, string? Name, string? KnownForDepartment, string? ProfilePath, string? Character, int? Order);

/// <summary>Job is TMDB's job title, for example "Director" or "Screenplay".</summary>
public sealed record TmdbCrewMember(int Id, string? Name, string? KnownForDepartment, string? ProfilePath, string? Job);

/// <summary>Where a title streams, by country code, sent when the request asks for append_to_response=watch/providers.</summary>
public sealed record TmdbTitleProviders(Dictionary<string, TmdbCountryOffers>? Results);

/// <summary>The providers in one country, by kind of offer. Streaming data comes from JustWatch through TMDB.</summary>
public sealed record TmdbCountryOffers(
    List<TmdbProviderRef>? Flatrate, List<TmdbProviderRef>? Free, List<TmdbProviderRef>? Ads,
    List<TmdbProviderRef>? Rent, List<TmdbProviderRef>? Buy);

public sealed record TmdbProviderRef(int ProviderId);

/// <summary>Tv ratings, sent when the request asks for append_to_response=content_ratings.</summary>
public sealed record TmdbContentRatings(List<TmdbContentRating>? Results);

public sealed record TmdbContentRating(
    [property: JsonPropertyName("iso_3166_1")] string? Code,
    string? Rating);

/// <summary>The ratings TMDB knows, by country code, from /certification/movie/list and /certification/tv/list.</summary>
public sealed record TmdbCertificationsResponse(Dictionary<string, List<TmdbCertification>>? Certifications);

public sealed record TmdbCertification(string? Certification);

public sealed record TmdbLanguage(
    [property: JsonPropertyName("iso_639_1")] string Code,
    string? EnglishName,
    string? Name);

public sealed record TmdbCountry(
    [property: JsonPropertyName("iso_3166_1")] string Code,
    string? EnglishName,
    string? NativeName);

public sealed record TmdbWatchProvidersResponse(List<TmdbWatchProvider>? Results);

public sealed record TmdbWatchProvider(int ProviderId, string? ProviderName, string? LogoPath);

/// <summary>TMDB sends "" for a missing date. Read that, or anything that isn't a full date, as null.</summary>
public sealed class TmdbDateConverter : JsonConverter<DateOnly?>
{
    public override DateOnly? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return null;
        var text = reader.GetString();
        return DateOnly.TryParseExact(text, "yyyy-MM-dd", out var date) ? date : null;
    }

    public override void Write(Utf8JsonWriter writer, DateOnly? value, JsonSerializerOptions options)
    {
        if (value is { } d) writer.WriteStringValue(d.ToString("yyyy-MM-dd"));
        else writer.WriteNullValue();
    }
}
