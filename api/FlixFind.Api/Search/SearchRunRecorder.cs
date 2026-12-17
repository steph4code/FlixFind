using System.Text.Json;
using System.Text.Json.Serialization;
using FlixFind.Data;
using FlixFind.Data.Entities;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Search;

/// <summary>Everything worth keeping about one search, as the search knew it. <see cref="SearchRunRecorder"/> turns it into a row.</summary>
public sealed record SearchRunData(
    int? UserId,
    string? Country,
    int Page,
    string Text,
    TimeSpan Duration,
    SearchIntentDto Intent,
    IReadOnlyList<ReferenceTitleDto> References,
    TasteProfile? Taste,
    IReadOnlyList<TitleCardDto> Results,
    IReadOnlyDictionary<long, string> ClosestLiked,
    WhyCall? WhyCall);

/// <summary>
/// Saves a <see cref="SearchRun"/> for each search, so a surprising result can be looked into afterwards. Best effort:
/// when saving fails it is logged and the search carries on. Stores the internal user id only, never an email or a name.
/// </summary>
public sealed class SearchRunRecorder(
    FlixFindDbContext db, IOptions<SearchOptions> options, TimeProvider clock, ILogger<SearchRunRecorder> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public async Task RecordAsync(SearchRunData data, CancellationToken ct)
    {
        var pageSize = options.Value.PageSize;
        var run = new SearchRun
        {
            RunId = Guid.NewGuid(),
            CreatedAt = clock.GetUtcNow(),
            UserId = data.UserId,
            Country = data.Country,
            Page = data.Page,
            SearchText = data.Text,
            DurationMs = (int)data.Duration.TotalMilliseconds,
            Intent = Serialize(data.Intent),
            References = Serialize(data.References),
            Taste = data.Taste is { IsActive: true } taste
                ? Serialize(new
                {
                    liked = taste.NamedLiked,
                    favoriteCount = taste.FavoriteTitles.Count,
                    dislikedCount = taste.Disliked.Count,
                    didNotFinishCount = taste.DidNotFinish.Count,
                })
                : null,
            Results = Serialize(data.Results.Select((r, i) => new
            {
                rank = (data.Page - 1) * pageSize + i + 1,
                titleId = r.TitleId,
                title = r.Title,
                year = r.Year,
                kind = r.Kind,
                originCountry = r.OriginCountry,
                imdbRating = r.ImdbRating,
                why = r.Why,
                closestLiked = data.ClosestLiked.GetValueOrDefault(r.TitleId),
            })),
            WhyCall = data.WhyCall is null ? null : Serialize(data.WhyCall),
        };

        try
        {
            db.SearchRuns.Add(run);
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Saving the search run failed");
            db.Entry(run).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
        }
    }

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Json);
}
