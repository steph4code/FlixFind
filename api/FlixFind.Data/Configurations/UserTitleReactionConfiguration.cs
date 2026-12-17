using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FlixFind.Data.Configurations;

public sealed class UserTitleReactionConfiguration : IEntityTypeConfiguration<UserTitleReaction>
{
    public void Configure(EntityTypeBuilder<UserTitleReaction> b)
    {
        b.ToTable("user_title_reaction", UserConfiguration.Schema, t =>
        {
            t.HasCheckConstraint("ck_user_title_reaction_rating", $"rating IN ({RatingColumn.CheckList()})");
            t.HasCheckConstraint("ck_user_title_reaction_says_something", "rating IS NOT NULL OR did_not_finish");
            t.HasCheckConstraint("ck_user_title_reaction_favorite_liked", "NOT is_favorite OR rating = 'liked'");
        });

        b.HasKey(x => new { x.UserId, x.TitleId }).HasName("pk_user_title_reaction");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.TitleId).HasColumnName("title_id");
        b.Property(x => x.Rating).HasColumnName("rating")
            .HasConversion(new ValueConverter<Rating, string>(
                v => v.ToDb(),
                v => RatingColumn.FromDb(v)));
        b.Property(x => x.DidNotFinish).HasColumnName("did_not_finish").HasDefaultValue(false);
        b.Property(x => x.IsFavorite).HasColumnName("is_favorite").HasDefaultValue(false);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasOne<User>().WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_user_title_reaction_user")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.TitleId)
            .HasConstraintName("fk_user_title_reaction_title")
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.TitleId).HasDatabaseName("ix_user_title_reaction_title");
        b.HasIndex(x => x.UserId).HasDatabaseName("ix_user_title_reaction_favorite").HasFilter("is_favorite");
    }
}
