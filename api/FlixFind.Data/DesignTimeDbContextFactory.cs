using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace FlixFind.Data;

/// <summary>
/// Used only by `dotnet ef`. Reads ConnectionStrings:FlixFind from dotnet user-secrets, and an environment
/// variable (ConnectionStrings__FlixFind) overrides it. Set it once with:
/// dotnet user-secrets set "ConnectionStrings:FlixFind" "Host=...;Password=..." --project api/FlixFind.Data
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<FlixFindDbContext>
{
    public FlixFindDbContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets<DesignTimeDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = config.GetConnectionString("FlixFind")
            ?? throw new InvalidOperationException(
                "No connection string. Run: dotnet user-secrets set \"ConnectionStrings:FlixFind\" \"<value>\" --project api/FlixFind.Data, or set ConnectionStrings__FlixFind.");

        var options = new DbContextOptionsBuilder<FlixFindDbContext>().UseFlixFindNpgsql(connectionString).Options;
        return new FlixFindDbContext(options);
    }
}
