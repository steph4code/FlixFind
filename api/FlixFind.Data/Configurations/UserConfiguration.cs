using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FlixFind.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public const string Schema = "account";

    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("user", Schema, t =>
        {
            t.HasCheckConstraint("ck_user_subtitles", $"subtitles IN ({SubtitlesColumn.CheckList()})");
            t.HasCheckConstraint("ck_user_default_min_rating", "default_min_rating BETWEEN 1 AND 10");
            t.HasCheckConstraint("ck_user_default_min_votes", "default_min_votes > 0");
        });

        b.HasKey(x => x.UserId);
        b.Property(x => x.UserId).HasColumnName("user_id").UseIdentityAlwaysColumn();
        b.Property(x => x.CognitoSub).HasColumnName("cognito_sub");
        b.Property(x => x.Subtitles).HasColumnName("subtitles")
            .HasDefaultValueSql($"'{Subtitles.Any.ToDb()}'")
            .HasConversion(new ValueConverter<Subtitles, string>(
                v => v.ToDb(),
                v => SubtitlesColumn.FromDb(v)));
        b.Property(x => x.HomeCountry).HasColumnName("home_country").HasColumnType("char(2)");
        b.Property(x => x.DefaultMinRating).HasColumnName("default_min_rating");
        b.Property(x => x.DefaultMinVotes).HasColumnName("default_min_votes");
        b.Property(x => x.IncludeSeen).HasColumnName("include_seen").HasDefaultValue(false);
        b.Property(x => x.IncludeWatchlist).HasColumnName("include_watchlist").HasDefaultValue(true);
        b.Property(x => x.IncludeSurprises).HasColumnName("include_surprises").HasDefaultValue(true);
        b.Property(x => x.PreferencesSavedAt).HasColumnName("preferences_saved_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasOne<Country>().WithMany()
            .HasForeignKey(x => x.HomeCountry)
            .HasConstraintName("fk_user_home_country")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.CognitoSub).IsUnique().HasDatabaseName("uq_user_cognito_sub");
        b.HasIndex(x => x.HomeCountry).HasDatabaseName("ix_user_home_country");
    }
}
