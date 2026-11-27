using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Data;

public sealed class FlixFindDbContext(DbContextOptions<FlixFindDbContext> options) : DbContext(options)
{
    public DbSet<TmdbMatchFailure> TmdbMatchFailures => Set<TmdbMatchFailure>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("catalog");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FlixFindDbContext).Assembly);
    }
}
