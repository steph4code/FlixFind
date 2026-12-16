using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FlixFind.Data;

/// <summary>The one place that configures Npgsql for FlixFind, so pgvector support is never forgotten.</summary>
public static class FlixFindDbOptions
{
    public static DbContextOptionsBuilder<TContext> UseFlixFindNpgsql<TContext>(
        this DbContextOptionsBuilder<TContext> options, string connectionString) where TContext : DbContext
    {
        options.UseNpgsql(connectionString, o => o.UseVector());
        return options;
    }

    /// <summary>For a data source made with <see cref="CreateDataSource"/>.</summary>
    public static DbContextOptionsBuilder<TContext> UseFlixFindNpgsql<TContext>(
        this DbContextOptionsBuilder<TContext> options, NpgsqlDataSource dataSource) where TContext : DbContext
    {
        options.UseNpgsql(dataSource, o => o.UseVector());
        return options;
    }

    /// <summary>For AddDbContext, whose callback receives the non-generic builder.</summary>
    public static DbContextOptionsBuilder UseFlixFindNpgsql(this DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, o => o.UseVector());

    public static DbContextOptionsBuilder UseFlixFindNpgsql(this DbContextOptionsBuilder options, NpgsqlDataSource dataSource) =>
        options.UseNpgsql(dataSource, o => o.UseVector());

    /// <summary>A data source that can read and write vector columns.</summary>
    public static NpgsqlDataSource CreateDataSource(string connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.UseVector();
        return builder.Build();
    }
}
