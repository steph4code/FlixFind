using FlixFind.Data;
using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace FlixFind.Import.Classification;

/// <summary>
/// Sends titles that are not classified yet to Anthropic as batches: countries take turns, and inside a country the
/// most-voted title goes first (see <see cref="RegionTurns"/>). Runs after the collect step,
/// so each night collects first and then submits. A later run collects what this one sends.
/// </summary>
public sealed class SubmitClassificationStep(
    IClassificationClient client,
    ClassificationAudit audit,
    IServiceScopeFactory scopes,
    IOptions<ClassificationOptions> options,
    TimeProvider time,
    ILogger<SubmitClassificationStep> logger) : IImportStep
{
    public string Name => "Submit classifications";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var opts = options.Value;
        var open = await audit.OpenBatchesAsync(ct);
        var failures = await audit.FailureHistoryAsync(ct);

        var skip = new HashSet<long>(open.SelectMany(b => b.TitleIds));
        skip.UnionWith(failures.Values.Where(f => f.Failures >= opts.MaxAttempts).Select(f => f.TitleId));

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();

        // Titles this run may classify. With an excluded country, a title that lists it among its origin countries is out.
        var eligible = db.Titles.AsNoTracking().Where(t => t.IsActive);
        if (ctx.ClassifyExcludeCountry is { } excluded)
            eligible = eligible.Where(t => !t.OriginCountries.Contains(excluded));
        if (ctx.Kind is { } kind)
            eligible = eligible.Where(t => t.Kind == kind);

        var cap = ctx.ClassifyCount is { } count ? Math.Min(opts.MaxTitlesPerRun, count) : opts.MaxTitlesPerRun;

        if (cap <= 0) return;

        var skipIds = skip.ToArray();
        var pickedIds = await PickByTurnsAsync(db, skipIds, ctx.ClassifyExcludeCountry, ctx.Kind, opts.MinCountryTitles, cap, ct);
        var byId = await eligible.Where(t => pickedIds.Contains(t.TitleId)).ToDictionaryAsync(t => t.TitleId, ct);
        var titles = pickedIds.Select(id => byId[id]).ToList();
        if (titles.Count == 0)
        {
            logger.LogInformation("No titles are waiting to be classified");
            return;
        }

        var ids = titles.Select(t => t.TitleId).ToArray();
        var credits = (await (
                from c in db.TitleCredits.AsNoTracking()
                join p in db.People.AsNoTracking() on c.PersonId equals p.PersonId
                where ids.Contains(c.TitleId)
                select new { c.TitleId, Credit = new CreditName(c.Role, p.Name, c.BillingOrder) })
            .ToListAsync(ct))
            .ToLookup(x => x.TitleId, x => x.Credit);

        var prompt = await scope.ServiceProvider.GetRequiredService<ClassificationPromptBuilder>()
            .BuildAsync(new ClassificationPromptOptions(WebSearch: false), ct);
        var promptVersion = string.IsNullOrWhiteSpace(opts.PromptVersion) ? prompt.Version : $"{opts.PromptVersion.Trim()} {prompt.Version}";

        // A title whose last attempt was refused goes to the fallback model, in its own batch.
        var groups = titles
            .GroupBy(t => failures.TryGetValue(t.TitleId, out var f) && f.LastWasRefusal ? opts.FallbackModel : opts.Model)
            .OrderBy(g => g.Key == opts.Model ? 0 : 1);

        foreach (var group in groups)
        {
            var requests = group
                .Select(t => new ClassificationRequest(t.TitleId, ClassificationUserMessage.Build(t, credits[t.TitleId].ToList())))
                .ToList();

            foreach (var chunk in ClassificationBatchPlanner.Split(requests, prompt))
            {
                ct.ThrowIfCancellationRequested();
                var batchId = await client.CreateBatchAsync(prompt, group.Key, chunk, ct);

                ctx.ClassificationBatches.Add(new ClassificationBatch
                {
                    ExternalId = batchId,
                    Kind = ClassificationBatch.Kinds.Classification,
                    Model = group.Key,
                    PromptVersion = promptVersion,
                    TitleIds = chunk.Select(r => r.TitleId).ToArray(),
                    Status = ClassificationBatch.Statuses.Open,
                });
                ctx.Stats.ClassificationSubmitted += chunk.Count;

                // Save at once: if the process dies now, the next run can still collect this batch.
                await audit.SaveRunAsync(ctx, ct);
                logger.LogInformation("Submitted classification batch {BatchId}: {Count} titles on {Model}", batchId, chunk.Count, group.Key);
            }
        }
    }

    /// <summary>
    /// The ids of up to <paramref name="cap"/> unclassified, active titles (of <paramref name="kind"/> when given): each country's most-voted title first, then
    /// each country's second, and so on. Countries with fewer than <paramref name="minCountryTitles"/> titles share one group.
    /// </summary>
    private static async Task<List<long>> PickByTurnsAsync(
        FlixFindDbContext db, long[] skipIds, string? excludedCountry, Kind? kind, int minCountryTitles, int cap, CancellationToken ct)
    {
        var sql = $"""
            WITH sized AS (
                SELECT title_id, kind, format_id, imdb_votes, origin_countries,
                       {RegionTurns.GroupSql("origin_countries[1]", "@min")} AS turn_group
                FROM catalog.title
                WHERE is_active
            ),
            pool AS (
                SELECT * FROM sized
                WHERE format_id IS NULL
                  AND NOT (title_id = ANY(@skip))
                  AND (@excluded IS NULL OR NOT (@excluded = ANY(origin_countries)))
                  AND (@kind IS NULL OR kind = @kind)
            ),
            ranked AS (
                SELECT title_id, coalesce(imdb_votes, 0) AS votes,
                       row_number() OVER (PARTITION BY turn_group ORDER BY coalesce(imdb_votes, 0) DESC, title_id) AS turn
                FROM pool
            )
            SELECT title_id AS "Value" FROM ranked ORDER BY turn, votes DESC, title_id LIMIT @cap
            """;
        return await db.Database.SqlQueryRaw<long>(sql,
                new NpgsqlParameter("min", minCountryTitles),
                new NpgsqlParameter("skip", skipIds),
                new NpgsqlParameter("excluded", NpgsqlDbType.Text) { Value = (object?)excludedCountry ?? DBNull.Value },
                new NpgsqlParameter("kind", NpgsqlDbType.Text) { Value = kind is { } k ? TitleTypeRules.ColumnValue(k) : DBNull.Value },
                new NpgsqlParameter("cap", cap))
            .ToListAsync(ct);
    }
}
