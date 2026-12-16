using FlixFind.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace FlixFind.Tests.Shared;

/// <summary>One throwaway Postgres for one test project's integration tests. Tests share the schema, so they run one at a time.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("pgvector/pgvector:pg17").Build();

    public NpgsqlDataSource DataSource { get; private set; } = null!;

    /// <summary>Full connection string, for tests that start the whole API.</summary>
    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        DataSource = FlixFindDbOptions.CreateDataSource(_container.GetConnectionString());

        // Real migrations, so constraint tests run against the schema that ships.
        var options = new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(DataSource).Options;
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

    public async Task<T?> ScalarAsync<T>(string sql)
    {
        await using var cmd = DataSource.CreateCommand(sql);
        var value = await cmd.ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)value;
    }
}
