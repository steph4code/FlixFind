using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class UserDefaultExclusionConfiguration : IEntityTypeConfiguration<UserDefaultExclusion>
{
    public void Configure(EntityTypeBuilder<UserDefaultExclusion> b)
    {
        b.ToTable("user_default_exclusion", UserConfiguration.Schema);

        b.HasKey(x => new { x.UserId, x.ContentWarningId }).HasName("pk_user_default_exclusion");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.ContentWarningId).HasColumnName("content_warning_id");

        b.HasOne<User>().WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_user_default_exclusion_user")
            .OnDelete(DeleteBehavior.Cascade);
        // Warnings retire (is_active = false) rather than being deleted, so a saved choice always resolves. They were
        // deleted once, in the SyncVocabulary migration, which first moved the choices it could to the new warnings.
        b.HasOne<ContentWarning>().WithMany()
            .HasForeignKey(x => x.ContentWarningId)
            .HasConstraintName("fk_user_default_exclusion_warning")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.ContentWarningId).HasDatabaseName("ix_user_default_exclusion_warning");
    }
}
