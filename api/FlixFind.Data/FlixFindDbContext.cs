using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Data;

public sealed class FlixFindDbContext(DbContextOptions<FlixFindDbContext> options) : DbContext(options)
{
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<StreamingService> StreamingServices => Set<StreamingService>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Title> Titles => Set<Title>();
    public DbSet<TmdbMatchFailure> TmdbMatchFailures => Set<TmdbMatchFailure>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserService> UserServices => Set<UserService>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("catalog");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FlixFindDbContext).Assembly);
    }
}
