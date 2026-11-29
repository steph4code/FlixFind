using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace FlixFind.Import.Imdb;

public sealed class StagingLoadException(string message, Exception inner) : Exception(message, inner);

public sealed partial class NpgsqlStagingLoader(NpgsqlDataSource dataSource, ILogger<NpgsqlStagingLoader> logger)
    : IStagingLoader
{
    public async Task<long> LoadAsync(StagingDataset ds, Stream gzipped, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await PrepareTableAsync(conn, ds, ct);

        // QUOTE E'\x01' keeps '"' in titles from being read as a quote. CSV format (unlike text) doesn't treat backslashes specially.
        var copySql =
            $"COPY {ds.Table} ({string.Join(", ", ds.Columns)}) " +
            @"FROM STDIN WITH (FORMAT csv, DELIMITER E'\t', NULL '\N', HEADER true, QUOTE E'\x01')";

        try
        {
            await using var gz = new GZipStream(gzipped, CompressionMode.Decompress, leaveOpen: true);
            using var reader = new StreamReader(gz, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false, bufferSize: 128 * 1024);
            await using var writer = await conn.BeginTextImportAsync(copySql, ct);

            var buffer = new char[64 * 1024];
            int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory(), ct)) > 0)
                await writer.WriteAsync(buffer.AsMemory(0, read), ct);
        }
        catch (PostgresException ex)
        {
            throw new StagingLoadException(DescribeFailure(ds, ex), ex);
        }
        catch (InvalidDataException ex)
        {
            throw new StagingLoadException($"{ds.FileName} is not a valid gzip file: {ex.Message}", ex);
        }

        await using var count = new NpgsqlCommand($"SELECT count(*) FROM {ds.Table}", conn);
        var rows = (long)(await count.ExecuteScalarAsync(ct))!;
        logger.LogInformation("Loaded {File} into {Table}: {Rows:N0} rows", ds.FileName, ds.Table, rows);
        return rows;
    }

    public async Task<long> CountAsync(StagingDataset ds, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var exists = new NpgsqlCommand("SELECT to_regclass(@t) IS NOT NULL", conn);
        exists.Parameters.AddWithValue("t", ds.Table);
        if (!(bool)(await exists.ExecuteScalarAsync(ct))!) return 0;

        await using var count = new NpgsqlCommand($"SELECT count(*) FROM {ds.Table}", conn);
        return (long)(await count.ExecuteScalarAsync(ct))!;
    }

    private static string DescribeFailure(StagingDataset ds, PostgresException ex)
    {
        // ex.Where looks like: COPY title_basics, line 12345, column genres: "..."
        var line = LineRegex().Match(ex.Where ?? "");
        var at = line.Success ? $" at line {line.Groups[1].Value}" : "";
        return $"Failed to load {ds.FileName}{at}: {ex.MessageText}";
    }

    private static async Task PrepareTableAsync(NpgsqlConnection conn, StagingDataset ds, CancellationToken ct)
    {
        var columns = string.Join(", ", ds.Columns.Select(c => $"{c} text"));
        var table = ds.Table[(ds.Table.IndexOf('.') + 1)..];

        await Exec(conn, "CREATE SCHEMA IF NOT EXISTS staging", ct);
        await Exec(conn, $"CREATE UNLOGGED TABLE IF NOT EXISTS {ds.Table} ({columns})", ct);
        await Exec(conn, $"TRUNCATE {ds.Table}", ct);

        // Drop indexes from the previous run so the COPY stays fast; the candidate step recreates what it needs.
        await using var list = new NpgsqlCommand(
            "SELECT indexname FROM pg_indexes WHERE schemaname = 'staging' AND tablename = @t", conn);
        list.Parameters.AddWithValue("t", table);
        var indexes = new List<string>();
        await using (var r = await list.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct))
                indexes.Add(r.GetString(0));

        foreach (var index in indexes)
            await Exec(conn, $"DROP INDEX IF EXISTS staging.\"{index}\"", ct);
    }

    private static async Task Exec(NpgsqlConnection conn, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    [GeneratedRegex(@"line (\d+)")]
    private static partial Regex LineRegex();
}
