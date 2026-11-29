using FlixFind.Import.Pipeline;
using Npgsql;

namespace FlixFind.Import.Imdb;

/// <summary>Copies the latest IMDb rating and vote count onto titles already in the catalog. No TMDB calls.</summary>
public sealed class RefreshImdbDataStep(NpgsqlDataSource dataSource) : IImportStep
{
    private const string UpdateSql = """
        UPDATE catalog.title t
        SET imdb_rating = c.imdb_rating, imdb_votes = c.imdb_votes, updated_at = now()
        FROM staging.candidate c
        WHERE c.imdb_id = t.imdb_id
          AND (t.imdb_rating, t.imdb_votes) IS DISTINCT FROM (c.imdb_rating, c.imdb_votes)
        """;

    public string Name => "Refresh IMDb ratings";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand(UpdateSql);
        cmd.CommandTimeout = 0;
        ctx.Stats.Updated += await cmd.ExecuteNonQueryAsync(ct);
    }
}
