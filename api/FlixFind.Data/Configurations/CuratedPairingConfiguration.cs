using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class CuratedPairingConfiguration : IEntityTypeConfiguration<CuratedPairing>
{
    public void Configure(EntityTypeBuilder<CuratedPairing> b)
    {
        b.ToTable("curated_pairing", t =>
            t.HasCheckConstraint("ck_curated_pairing_distinct", "liked_title_id <> recommended_title_id"));

        b.HasKey(x => x.PairingId).HasName("pk_curated_pairing");
        b.Property(x => x.PairingId).HasColumnName("pairing_id").UseIdentityAlwaysColumn();
        b.Property(x => x.LikedTitleId).HasColumnName("liked_title_id");
        b.Property(x => x.RecommendedTitleId).HasColumnName("recommended_title_id");
        b.Property(x => x.Reason).HasColumnName("reason");
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);

        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.LikedTitleId)
            .HasConstraintName("fk_curated_pairing_liked_title")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.RecommendedTitleId)
            .HasConstraintName("fk_curated_pairing_recommended_title")
            .OnDelete(DeleteBehavior.Cascade);

        // The unique index also serves lookups by liked title; the recommended side needs its own for the FK.
        b.HasIndex(x => new { x.LikedTitleId, x.RecommendedTitleId }).IsUnique().HasDatabaseName("uq_curated_pairing");
        b.HasIndex(x => x.RecommendedTitleId).HasDatabaseName("ix_curated_pairing_recommended_title");
    }
}
