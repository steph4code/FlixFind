using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class WatchlistItemConfiguration : IEntityTypeConfiguration<WatchlistItem>
{
    public void Configure(EntityTypeBuilder<WatchlistItem> b)
    {
        b.ToTable("watchlist_item", UserConfiguration.Schema);

        b.HasKey(x => new { x.UserId, x.TitleId }).HasName("pk_watchlist_item");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.TitleId).HasColumnName("title_id");
        b.Property(x => x.AddedAt).HasColumnName("added_at").HasDefaultValueSql("now()");
        b.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);
        b.Property(x => x.DeletedAt).HasColumnName("deleted_at");
        b.Property(x => x.Source).HasColumnName("source").HasMaxLength(100);

        b.HasOne<User>().WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_watchlist_item_user")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.TitleId)
            .HasConstraintName("fk_watchlist_item_title")
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.TitleId).HasDatabaseName("ix_watchlist_item_title");
        b.HasIndex(x => new { x.UserId, x.AddedAt }).IsDescending(false, true)
            .HasDatabaseName("ix_watchlist_item_user_added").HasFilter("NOT is_deleted");
    }
}
