using System.IO.Compression;
using System.Text;
using FlixFind.Data;
using FlixFind.Import;
using Microsoft.EntityFrameworkCore;
using FlixFind.Import.Imdb;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;
using Testcontainers.PostgreSql;

namespace FlixFind.Api.Tests;

/// <summary>One throwaway Postgres for all integration tests. Tests share the staging schema, so they run one at a time.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("pgvector/pgvector:pg17").Build();

    public NpgsqlDataSource DataSource { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        DataSource = NpgsqlDataSource.Create(_container.GetConnectionString());

        // Real migrations, so constraint tests run against the schema that ships.
        var options = new DbContextOptionsBuilder<FlixFindDbContext>().UseNpgsql(DataSource).Options;
        await using var db = new FlixFindDbContext(options);
        await db.Database.MigrateAsync();
    }

    public async Task ExecAsync(string sql)
    {
        await using var cmd = DataSource.CreateCommand(sql);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        await DataSource.DisposeAsync();
        await _container.DisposeAsync();
    }

    public NpgsqlStagingLoader CreateLoader() => new(DataSource, NullLogger<NpgsqlStagingLoader>.Instance);

    public static ImdbDatasets CreateDatasets() => new();

    public async Task<T?> ScalarAsync<T>(string sql)
    {
        await using var cmd = DataSource.CreateCommand(sql);
        var value = await cmd.ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)value;
    }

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

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
