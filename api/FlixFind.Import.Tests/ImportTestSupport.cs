using System.IO.Compression;
using System.Text;
using FlixFind.Import;
using FlixFind.Import.Imdb;
using FlixFind.Tests.Shared;
using Microsoft.Extensions.Logging.Abstractions;

namespace FlixFind.Import.Tests;

/// <summary>Import-only helpers on top of the shared Postgres fixture.</summary>
public static class ImportTestSupport
{
    public static NpgsqlStagingLoader CreateLoader(this PostgresFixture db) => new(db.DataSource, NullLogger<NpgsqlStagingLoader>.Instance);

    public static ImdbDatasets CreateDatasets() => new();

    public static MemoryStream Gzip(string text)
    {
        var buffer = new MemoryStream();
        using (var gz = new GZipStream(buffer, CompressionLevel.Fastest, leaveOpen: true))
            gz.Write(new UTF8Encoding(false).GetBytes(text));
        buffer.Position = 0;
        return buffer;
    }

    /// <summary>Builds a TSV from rows of columns, using tabs and LF.</summary>
    public static string Tsv(params string[] lines) => string.Join("\n", lines) + "\n";
}
