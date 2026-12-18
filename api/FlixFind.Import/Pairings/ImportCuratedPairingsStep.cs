using System.Text.Json;
using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Import.Pairings;

/// <summary>
/// Loads Data/curated-pairings.json into catalog.curated_pairing. Each line names its titles; this finds them in the
/// catalog (see <see cref="PairingTitleResolver"/>), adds new pairs, updates the reason on existing ones, and
/// deactivates rows that are no longer in the file. Lines it cannot use are collected in
/// <see cref="ImportStats.PairingIssues"/> and printed at the end of the run. Safe to run again at any time.
/// </summary>
public sealed class ImportCuratedPairingsStep(
    IServiceScopeFactory scopes,
    CuratedPairingsFile file,
    ILogger<ImportCuratedPairingsStep> logger) : IImportStep
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string Name => "Import curated pairings";

    /// <summary>A line that matched both titles, ready to save.</summary>
    internal sealed record WantedPairing(long LikedTitleId, long RecommendedTitleId, string Reason);

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var entries = await ReadFileAsync(ct);

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();

        var rows = await db.Titles.AsNoTracking()
            .Where(t => t.IsActive)
            .Select(t => new { t.TitleId, t.Kind, t.DisplayTitle, t.OriginalTitle, t.ReleaseDate, t.OriginCountries })
            .ToListAsync(ct);
        var resolver = new PairingTitleResolver(rows.Select(t =>
            new TitleRow(t.TitleId, t.Kind, t.DisplayTitle, t.OriginalTitle, t.ReleaseDate?.Year, t.OriginCountries)));

        var (wanted, issues) = Plan(entries, resolver);

        var existing = await db.CuratedPairings.ToDictionaryAsync(p => (p.LikedTitleId, p.RecommendedTitleId), ct);
        var kept = new HashSet<(long, long)>();
        foreach (var pair in wanted)
        {
            var key = (pair.LikedTitleId, pair.RecommendedTitleId);
            kept.Add(key);
            if (existing.TryGetValue(key, out var row))
            {
                if (row.Reason == pair.Reason && row.IsActive) continue;
                row.Reason = pair.Reason;
                row.IsActive = true;
                ctx.Stats.PairingsUpdated++;
            }
            else
            {
                db.CuratedPairings.Add(new CuratedPairing
                {
                    LikedTitleId = pair.LikedTitleId,
                    RecommendedTitleId = pair.RecommendedTitleId,
                    Reason = pair.Reason,
                });
                ctx.Stats.PairingsAdded++;
            }
        }

        // Gone from the file (or unmatched this run): keep the row, stop using it.
        foreach (var (key, row) in existing)
        {
            if (kept.Contains(key) || !row.IsActive) continue;
            row.IsActive = false;
            ctx.Stats.PairingsDeactivated++;
        }

        await db.SaveChangesAsync(ct);

        ctx.Stats.PairingIssues.AddRange(issues);
        foreach (var issue in issues)
            logger.LogWarning("Curated pairing: {Issue}", issue);
        logger.LogInformation(
            "Curated pairings: {Added} added, {Updated} updated, {Deactivated} deactivated, {Issues} lines not imported",
            ctx.Stats.PairingsAdded, ctx.Stats.PairingsUpdated, ctx.Stats.PairingsDeactivated, issues.Count);
    }

    /// <summary>Matches every line to catalog titles. Lines with any problem are reported and left out; the rest are returned.</summary>
    internal static (List<WantedPairing> Wanted, List<PairingIssue> Issues) Plan(
        IReadOnlyList<PairingEntry?> entries, PairingTitleResolver resolver)
    {
        var wanted = new List<WantedPairing>();
        var issues = new List<PairingIssue>();
        var seen = new HashSet<(long, long)>();

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var label = Label(i + 1, entry);
            if (entry is null)
            {
                issues.Add(new PairingIssue(PairingIssueKind.Invalid, label, "The line is empty."));
                continue;
            }

            var problem = Validate(entry, out var likedKind, out var recommendedKind);
            if (problem is not null)
            {
                issues.Add(new PairingIssue(PairingIssueKind.Invalid, label, problem));
                continue;
            }

            var liked = resolver.Resolve(entry.LikedFlickName, entry.LikedYear, likedKind);
            var recommended = resolver.Resolve(entry.RecommendedFlickName, entry.RecommendedYear, recommendedKind);
            var before = issues.Count;
            ReportUnmatched(issues, label, "Liked title", entry.LikedFlickName, entry.LikedYear, liked);
            ReportUnmatched(issues, label, "Recommended title", entry.RecommendedFlickName, entry.RecommendedYear, recommended);
            if (recommended.Title is { } found && !PairingTitleResolver.HasCountry(found, entry.RecommendedCountry))
            {
                issues.Add(new PairingIssue(PairingIssueKind.CountryMismatch, label,
                    $"The file says {entry.RecommendedCountry.ToUpperInvariant()}, but {found} is from {string.Join(", ", found.OriginCountries)}."));
            }

            if (issues.Count > before) continue;

            var key = (liked.Title!.TitleId, recommended.Title!.TitleId);
            if (key.Item1 == key.Item2)
            {
                issues.Add(new PairingIssue(PairingIssueKind.Invalid, label, $"Both names matched the same title, {liked.Title}."));
                continue;
            }

            if (!seen.Add(key))
            {
                issues.Add(new PairingIssue(PairingIssueKind.Duplicate, label, $"{liked.Title} and {recommended.Title} are already paired on an earlier line."));
                continue;
            }

            wanted.Add(new WantedPairing(key.Item1, key.Item2, entry.ReasonWhy.Trim()));
        }

        return (wanted, issues);
    }

    private static void ReportUnmatched(List<PairingIssue> issues, string label, string side, string name, int year, TitleMatch match)
    {
        switch (match.Outcome)
        {
            case TitleMatchOutcome.NotFound:
                issues.Add(new PairingIssue(PairingIssueKind.NotFound, label,
                    $"{side} \"{name}\" ({year}): no active title with that name, kind and a release year within one year."));
                break;
            case TitleMatchOutcome.Ambiguous:
                issues.Add(new PairingIssue(PairingIssueKind.Ambiguous, label,
                    $"{side} \"{name}\" ({year}) fits {match.Candidates.Count} titles: {string.Join("; ", match.Candidates)}."));
                break;
        }
    }

    private static string? Validate(PairingEntry e, out Kind likedKind, out Kind recommendedKind)
    {
        likedKind = recommendedKind = default;
        if (string.IsNullOrWhiteSpace(e.LikedFlickName)) return "likedFlickName is empty.";
        if (string.IsNullOrWhiteSpace(e.RecommendedFlickName)) return "recommendedFlickName is empty.";
        if (e.LikedYear <= 0) return "likedYear is missing.";
        if (e.RecommendedYear <= 0) return "recommendedYear is missing.";
        if (!TryParseKind(e.LikedKind, out likedKind)) return $"likedKind \"{e.LikedKind}\" must be \"tv\" or \"movie\".";
        if (!TryParseKind(e.RecommendedKind, out recommendedKind)) return $"recommendedKind \"{e.RecommendedKind}\" must be \"tv\" or \"movie\".";
        if (e.RecommendedCountry is not { Length: 2 } || !e.RecommendedCountry.All(char.IsAsciiLetter))
            return $"recommendedCountry \"{e.RecommendedCountry}\" must be a two-letter country code.";
        if (string.IsNullOrWhiteSpace(e.ReasonWhy)) return "reasonWhy is empty.";
        return null;
    }

    private static bool TryParseKind(string? text, out Kind kind)
    {
        kind = default;
        switch (text)
        {
            case "movie": kind = Kind.Movie; return true;
            case "tv": kind = Kind.Tv; return true;
            default: return false;
        }
    }

    private static string Label(int number, PairingEntry? e) =>
        e is null ? $"Line {number}" : $"Line {number} ({e.LikedFlickName} -> {e.RecommendedFlickName})";

    private async Task<List<PairingEntry?>> ReadFileAsync(CancellationToken ct)
    {
        string json;
        try
        {
            json = await File.ReadAllTextAsync(file.Path, ct);
        }
        catch (IOException e)
        {
            throw new InvalidOperationException($"Couldn't read the curated pairings file at {file.Path}: {e.Message}", e);
        }

        try
        {
            return JsonSerializer.Deserialize<List<PairingEntry?>>(json, JsonOptions)
                   ?? throw new InvalidOperationException($"{file.Path} is empty; expected a JSON array.");
        }
        catch (JsonException e)
        {
            throw new InvalidOperationException($"{file.Path} isn't valid pairings JSON: {e.Message}", e);
        }
    }
}
