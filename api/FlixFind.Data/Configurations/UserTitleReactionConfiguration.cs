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
            t.HasCheckConstraint("ck_user_title_reaction_reaction", $"reaction IN ({ReactionColumn.CheckList()})"));

        b.HasKey(x => new { x.UserId, x.TitleId }).HasName("pk_user_title_reaction");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.TitleId).HasColumnName("title_id");
        b.Property(x => x.Reaction).HasColumnName("reaction")
            .HasConversion(new ValueConverter<Reaction, string>(
                v => v.ToDb(),
                v => ReactionColumn.FromDb(v)));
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
    }
}
