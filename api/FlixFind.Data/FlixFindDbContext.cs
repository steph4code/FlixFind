using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlixFind.Data;

public sealed class FlixFindDbContext(DbContextOptions<FlixFindDbContext> options) : DbContext(options)
{
    public DbSet<AgeRating> AgeRatings => Set<AgeRating>();
    public DbSet<Audience> Audiences => Set<Audience>();
    public DbSet<BasedOn> BasedOn => Set<BasedOn>();
    public DbSet<ContentWarning> ContentWarnings => Set<ContentWarning>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<CuratedPairing> CuratedPairings => Set<CuratedPairing>();
    public DbSet<Ending> Endings => Set<Ending>();
    public DbSet<Format> Formats => Set<Format>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<ProtagonistAge> ProtagonistAges => Set<ProtagonistAge>();
    public DbSet<SearchRun> SearchRuns => Set<SearchRun>();
    public DbSet<StreamingService> StreamingServices => Set<StreamingService>();
    public DbSet<TagCategory> TagCategories => Set<TagCategory>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<TimePeriod> TimePeriods => Set<TimePeriod>();
    public DbSet<TitleAgeRating> TitleAgeRatings => Set<TitleAgeRating>();
    public DbSet<TitleContentWarning> TitleContentWarnings => Set<TitleContentWarning>();
    public DbSet<TitleCredit> TitleCredits => Set<TitleCredit>();
    public DbSet<TitleGenre> TitleGenres => Set<TitleGenre>();
    public DbSet<TitleProvider> TitleProviders => Set<TitleProvider>();
    public DbSet<TitleTag> TitleTags => Set<TitleTag>();
    public DbSet<Title> Titles => Set<Title>();
    public DbSet<TmdbMatchFailure> TmdbMatchFailures => Set<TmdbMatchFailure>();
    public DbSet<UserDefaultExclusion> UserDefaultExclusions => Set<UserDefaultExclusion>();
    public DbSet<UserService> UserServices => Set<UserService>();
    public DbSet<UserTitleReaction> UserTitleReactions => Set<UserTitleReaction>();
    public DbSet<User> Users => Set<User>();
    public DbSet<WatchlistItem> WatchlistItems => Set<WatchlistItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");
        modelBuilder.HasDefaultSchema("catalog");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FlixFindDbContext).Assembly);
    }
}
