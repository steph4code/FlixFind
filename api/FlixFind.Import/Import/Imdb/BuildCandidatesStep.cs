using FlixFind.Import.Pipeline;
using Microsoft.Extensions.Options;
using Npgsql;

namespace FlixFind.Import.Imdb;

/// <summary>Rebuilds staging.candidate: the IMDb titles request 2 will try to match on TMDB.</summary>
public sealed class BuildCandidatesStep(NpgsqlDataSource dataSource, IOptions<CatalogImportOptions> options) : IImportStep
{
    // Season/episode counts are only set for tv types, and stay null when IMDb has no episode rows for the series.
    private const string CandidateSql = """
        CREATE UNLOGGED TABLE staging.candidate AS
        WITH ep AS (
            SELECT parent_tconst,
                   count(*)::int AS episode_count,
                   nullif(count(DISTINCT season_number) FILTER (WHERE season_number IS NOT NULL), 0)::int AS season_count
            FROM staging.title_episode
            GROUP BY parent_tconst
        )
        SELECT b.tconst                          AS imdb_id,
               b.title_type                      AS title_type,
               b.primary_title                   AS primary_title,
               b.original_title                  AS original_title,
               b.start_year::int                 AS start_year,
               b.end_year::int                   AS end_year,
               b.runtime_minutes::int            AS runtime_minutes,
               r.average_rating::numeric(3,1)    AS imdb_rating,
               r.num_votes::int                  AS imdb_votes,
               CASE WHEN b.title_type = ANY(@tvTypes) THEN ep.season_count END  AS season_count,
               CASE WHEN b.title_type = ANY(@tvTypes) THEN ep.episode_count END AS episode_count
        FROM staging.title_basics b
        JOIN staging.title_ratings r ON r.tconst = b.tconst
        LEFT JOIN ep ON ep.parent_tconst = b.tconst
        WHERE b.title_type = ANY(@types)
          AND coalesce(b.is_adult, '0') = '0'
          AND r.num_votes::int >= @minVotes
        """;

    public string Name => "Build candidates";

    public async Task ExecuteAsync(ImportContext ctx, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);

        // Indexes the candidate query needs; the loader drops them again before the next COPY.
        await Exec(conn, "CREATE INDEX IF NOT EXISTS ix_title_ratings_tconst ON staging.title_ratings (tconst)", ct);
        await Exec(conn, "CREATE INDEX IF NOT EXISTS ix_title_episode_parent_tconst ON staging.title_episode (parent_tconst)", ct);
        await Exec(conn, "ANALYZE staging.title_basics", ct);
        await Exec(conn, "ANALYZE staging.title_ratings", ct);
        await Exec(conn, "ANALYZE staging.title_episode", ct);

        await Exec(conn, "DROP TABLE IF EXISTS staging.candidate", ct);
        await using (var create = new NpgsqlCommand(CandidateSql, conn))
        {
            create.CommandTimeout = 0;
            create.Parameters.AddWithValue("types", TitleTypeRules.TypeNames);
            create.Parameters.AddWithValue("tvTypes", TitleTypeRules.TvTypeNames);
            create.Parameters.AddWithValue("minVotes", options.Value.MinVotes);
            await create.ExecuteNonQueryAsync(ct);
        }

        await Exec(conn, "CREATE INDEX ix_candidate_votes ON staging.candidate (imdb_votes DESC, imdb_id)", ct);
        await Exec(conn, "CREATE INDEX ix_candidate_imdb_id ON staging.candidate (imdb_id)", ct);

        await using var counts = new NpgsqlCommand(
            "SELECT title_type, count(*) FROM staging.candidate GROUP BY title_type", conn);
        await using var reader = await counts.ExecuteReaderAsync(ct);
        ctx.Stats.CandidatesByType.Clear();
        while (await reader.ReadAsync(ct))
            ctx.Stats.CandidatesByType[reader.GetString(0)] = reader.GetInt64(1);
        ctx.Stats.CandidateTotal = ctx.Stats.CandidatesByType.Values.Sum();
    }

    private static async Task Exec(NpgsqlConnection conn, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn) { CommandTimeout = 0 };
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
