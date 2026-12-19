using FlixFind.Ai.Embedding;
using FlixFind.Data;
using FlixFind.Import.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector;

namespace FlixFind.Import.Embedding;

/// <summary>
/// Embeds classified titles that have no embedding yet, or one made by a different model, so search can find them by
/// meaning. Runs last, so it sees titles this run just classified. Saves after every batch; a failed batch stops the
/// step and leaves those titles for the next run.
/// </summary>
public sealed class EmbedTitlesStep(
    IServiceScopeFactory scopes,
    IOptions<VoyageOptions> options,
    TimeProvider time,
    ILogger<EmbedTitlesStep> logger) : IImportStep
{
    public string Name => "Embed titles";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        var opts = options.Value;
        var cap = ctx.EmbedCount is { } count ? Math.Min(opts.MaxTitlesPerRun, count) : opts.MaxTitlesPerRun;
        var model = opts.StoredModel;
        var done = 0;

        while (done < cap)
        {
            ct.ThrowIfCancellationRequested();
            var take = Math.Min(opts.BatchSize, cap - done);

            // A fresh scope per batch: the typed client is transient and the change tracker stays small.
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FlixFindDbContext>();

            // Embedded titles leave this query once saved, so each pass picks up the next ones.
            var titles = await db.Titles
                .Where(t => t.IsActive && t.SearchOverview != null && (t.Embedding == null || t.EmbeddingModel != model))
                .OrderByDescending(t => t.ImdbVotes ?? 0).ThenBy(t => t.TitleId)
                .Take(take)
                .ToListAsync(ct);
            if (titles.Count == 0) break;

            var texts = titles.Select(EmbeddingText.Build).ToList();
            var usable = titles.Where((_, i) => texts[i] is not null).ToList();
            if (usable.Count == 0) break;

            IReadOnlyList<float[]> vectors;
            try
            {
                vectors = await scope.ServiceProvider.GetRequiredService<IEmbeddingClient>()
                    .EmbedAsync(texts.OfType<string>().ToList(), EmbeddingInputType.Document, ct);
            }
            catch (Exception e) when (e is HttpRequestException or InvalidOperationException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                // The message holds a status code at most, never title text.
                logger.LogWarning("Embedding batch of {Count} titles failed, stopping until the next run: {Message}", usable.Count, e.Message);
                break;
            }

            var now = time.GetUtcNow();
            for (var i = 0; i < usable.Count; i++)
            {
                usable[i].Embedding = new HalfVector(Array.ConvertAll(vectors[i], f => (Half)f));
                usable[i].EmbeddingModel = model;
                usable[i].UpdatedAt = now;
            }

            await db.SaveChangesAsync(ct);
            done += usable.Count;
            ctx.Stats.Embedded += usable.Count;
            logger.LogInformation("Embedded {Count} titles with {Model}", usable.Count, model);
        }
    }
}
