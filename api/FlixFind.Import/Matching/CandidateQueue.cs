using FlixFind.Data.Entities;
using FlixFind.Import.Pipeline;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace FlixFind.Import.Matching;

/// <summary>
/// The IMDb candidates still to match, most votes first. Reads one page at a time with a keyset cursor
/// (the votes and id of the last candidate seen), so a stopped run resumes where it left off.
/// </summary>
public sealed class CandidateQueue(NpgsqlDataSource dataSource, IOptions<CatalogImportOptions> options, TimeProvider time)
{
    private const string QueueSql = """
        SELECT c.imdb_id, c.title_type, c.primary_title, c.original_title, c.start_year, c.end_year,
               c.runtime_minutes, c.imdb_rating, c.imdb_votes, c.season_count, c.episode_count
        FROM staging.candidate c
        WHERE NOT EXISTS (SELECT 1 FROM catalog.title t WHERE t.imdb_id = c.imdb_id)
          AND NOT EXISTS (SELECT 1 FROM catalog.tmdb_match_failure f
                          WHERE f.imdb_id = c.imdb_id AND f.attempted_at > @cutoff)
          AND (c.imdb_votes < @afterVotes OR (c.imdb_votes = @afterVotes AND c.imdb_id > @afterId))
          AND (@types IS NULL OR c.title_type = ANY(@types))
        ORDER BY c.imdb_votes DESC, c.imdb_id
        LIMIT @n
        """;

    /// <summary>The next <paramref name="size"/> candidates after the cursor; only those of <paramref name="kind"/> when it is given.</summary>
    public async Task<List<Candidate>> ReadAsync(int afterVotes, string afterId, int size, Kind? kind, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand(QueueSql);
        cmd.Parameters.AddWithValue("cutoff", time.GetUtcNow().AddDays(-options.Value.RetryDays));
        cmd.Parameters.AddWithValue("afterVotes", afterVotes);
        cmd.Parameters.AddWithValue("afterId", afterId);
        cmd.Parameters.AddWithValue("n", size);
        cmd.Parameters.Add(new NpgsqlParameter("types", NpgsqlDbType.Array | NpgsqlDbType.Text)
        {
            Value = kind is { } k ? TitleTypeRules.TypeNamesOf(k) : DBNull.Value,
        });

        var list = new List<Candidate>(size);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new Candidate(
                r.GetString(0), r.GetString(1), r.GetString(2),
                r.IsDBNull(3) ? null : r.GetString(3),
                r.IsDBNull(4) ? null : r.GetInt32(4),
                r.IsDBNull(5) ? null : r.GetInt32(5),
                r.IsDBNull(6) ? null : r.GetInt32(6),
                r.IsDBNull(7) ? null : r.GetDecimal(7),
                r.IsDBNull(8) ? null : r.GetInt32(8),
                r.IsDBNull(9) ? null : r.GetInt32(9),
                r.IsDBNull(10) ? null : r.GetInt32(10)));
        }

        return list;
    }
}
