using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class TitleGenreConfiguration : IEntityTypeConfiguration<TitleGenre>
{
    public void Configure(EntityTypeBuilder<TitleGenre> b)
    {
        b.ToTable("title_genre");

        b.HasKey(x => new { x.TitleId, x.GenreId }).HasName("pk_title_genre");
        b.Property(x => x.TitleId).HasColumnName("title_id");
        b.Property(x => x.GenreId).HasColumnName("genre_id");
        b.Property(x => x.IsCentral).HasColumnName("is_central").HasDefaultValue(false);

        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.TitleId)
            .HasConstraintName("fk_title_genre_title")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Genre>().WithMany()
            .HasForeignKey(x => x.GenreId)
            .HasConstraintName("fk_title_genre_genre")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.GenreId).HasDatabaseName("ix_title_genre_genre");
    }
}

public sealed class TitleTagConfiguration : IEntityTypeConfiguration<TitleTag>
{
    public void Configure(EntityTypeBuilder<TitleTag> b)
    {
        b.ToTable("title_tag");

        b.HasKey(x => new { x.TitleId, x.TagId }).HasName("pk_title_tag");
        b.Property(x => x.TitleId).HasColumnName("title_id");
        b.Property(x => x.TagId).HasColumnName("tag_id");
        b.Property(x => x.IsCentral).HasColumnName("is_central").HasDefaultValue(false);

        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.TitleId)
            .HasConstraintName("fk_title_tag_title")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Tag>().WithMany()
            .HasForeignKey(x => x.TagId)
            .HasConstraintName("fk_title_tag_tag")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.TagId).HasDatabaseName("ix_title_tag_tag");
    }
}

public sealed class TitleContentWarningConfiguration : IEntityTypeConfiguration<TitleContentWarning>
{
    public void Configure(EntityTypeBuilder<TitleContentWarning> b)
    {
        b.ToTable("title_content_warning");

        b.HasKey(x => new { x.TitleId, x.ContentWarningId }).HasName("pk_title_content_warning");
        b.Property(x => x.TitleId).HasColumnName("title_id");
        b.Property(x => x.ContentWarningId).HasColumnName("content_warning_id");
        b.Property(x => x.IsPresent).HasColumnName("is_present");

        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.TitleId)
            .HasConstraintName("fk_title_content_warning_title")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<ContentWarning>().WithMany()
            .HasForeignKey(x => x.ContentWarningId)
            .HasConstraintName("fk_title_content_warning_warning")
            .OnDelete(DeleteBehavior.Restrict);

        // The "leave out anything with" filter only asks about warnings that are present.
        b.HasIndex(x => x.ContentWarningId).HasDatabaseName("ix_title_content_warning_present")
            .HasFilter("is_present");
    }
}
