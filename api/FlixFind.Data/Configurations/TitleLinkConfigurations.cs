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

        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.TitleId)
            .HasConstraintName("fk_title_content_warning_title")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<ContentWarning>().WithMany()
            .HasForeignKey(x => x.ContentWarningId)
            .HasConstraintName("fk_title_content_warning_warning")
            .OnDelete(DeleteBehavior.Restrict);

        // The "leave out anything with" filter looks titles up by warning.
        b.HasIndex(x => x.ContentWarningId).HasDatabaseName("ix_title_content_warning_warning");
    }
}

public sealed class TitleCreditConfiguration : IEntityTypeConfiguration<TitleCredit>
{
    public void Configure(EntityTypeBuilder<TitleCredit> b)
    {
        b.ToTable("title_credit", t => t.HasCheckConstraint("ck_title_credit_role",
            $"role IN ({string.Join(",", TitleCredit.Roles.All.Select(r => $"'{r}'"))})"));

        b.HasKey(x => new { x.TitleId, x.PersonId, x.Role }).HasName("pk_title_credit");
        b.Property(x => x.TitleId).HasColumnName("title_id");
        b.Property(x => x.PersonId).HasColumnName("person_id");
        b.Property(x => x.Role).HasColumnName("role");
        b.Property(x => x.Character).HasColumnName("character");
        b.Property(x => x.BillingOrder).HasColumnName("billing_order");

        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.TitleId)
            .HasConstraintName("fk_title_credit_title")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Person>().WithMany()
            .HasForeignKey(x => x.PersonId)
            .HasConstraintName("fk_title_credit_person")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.PersonId).HasDatabaseName("ix_credit_person");
    }
}

public sealed class TitleAgeRatingConfiguration : IEntityTypeConfiguration<TitleAgeRating>
{
    public void Configure(EntityTypeBuilder<TitleAgeRating> b)
    {
        b.ToTable("title_age_rating");

        b.HasKey(x => new { x.TitleId, x.Country }).HasName("pk_title_age_rating");
        b.Property(x => x.TitleId).HasColumnName("title_id");
        b.Property(x => x.Country).HasColumnName("country").HasColumnType("char(2)");
        b.Property(x => x.RawRating).HasColumnName("raw_rating");
        b.Property(x => x.MinAge).HasColumnName("min_age");

        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.TitleId)
            .HasConstraintName("fk_title_age_rating_title")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Country>().WithMany()
            .HasForeignKey(x => x.Country)
            .HasConstraintName("fk_title_age_rating_country")
            .OnDelete(DeleteBehavior.Restrict);

        // "Suitable for this age in my country."
        b.HasIndex(x => new { x.Country, x.MinAge }).HasDatabaseName("ix_title_age_rating_country_age");
    }
}

public sealed class TitleProviderConfiguration : IEntityTypeConfiguration<TitleProvider>
{
    public void Configure(EntityTypeBuilder<TitleProvider> b)
    {
        // Lives in the avail schema, next to streaming_service.
        b.ToTable("title_provider", StreamingServiceConfiguration.Schema);

        b.HasKey(x => new { x.TitleId, x.Country, x.ServiceId }).HasName("pk_title_provider");
        b.Property(x => x.TitleId).HasColumnName("title_id");
        b.Property(x => x.Country).HasColumnName("country").HasColumnType("char(2)");
        b.Property(x => x.ServiceId).HasColumnName("service_id");
        b.Property(x => x.FirstSeen).HasColumnName("first_seen");

        b.HasOne<Title>().WithMany()
            .HasForeignKey(x => x.TitleId)
            .HasConstraintName("fk_title_provider_title")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Country>().WithMany()
            .HasForeignKey(x => x.Country)
            .HasConstraintName("fk_title_provider_country")
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<StreamingService>().WithMany()
            .HasForeignKey(x => x.ServiceId)
            .HasConstraintName("fk_title_provider_service")
            .OnDelete(DeleteBehavior.Restrict);

        // "What is on my services in my country."
        b.HasIndex(x => new { x.Country, x.ServiceId }).HasDatabaseName("ix_title_provider_country_service");
    }
}
