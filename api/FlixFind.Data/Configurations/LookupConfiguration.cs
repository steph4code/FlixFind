using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

/// <summary>Maps one <see cref="LookupEntry"/> table. Subclasses only name the table and its id column.</summary>
public abstract class LookupConfiguration<T>(string table, string idColumn) : IEntityTypeConfiguration<T>
    where T : LookupEntry
{
    public void Configure(EntityTypeBuilder<T> b)
    {
        b.ToTable(table);

        b.HasKey(x => x.Id).HasName($"pk_{table}");
        b.Property(x => x.Id).HasColumnName(idColumn).ValueGeneratedNever();
        b.Property(x => x.Slug).HasColumnName("slug");
        b.Property(x => x.Label).HasColumnName("label");
        b.Property(x => x.Description).HasColumnName("description");
        b.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue((short)0);
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);

        b.HasIndex(x => x.Slug).IsUnique().HasDatabaseName($"uq_{table}_slug");

        ConfigureMore(b);
    }

    /// <summary>Maps the columns only one vocabulary has. The shared columns are already mapped.</summary>
    protected virtual void ConfigureMore(EntityTypeBuilder<T> b) { }
}

public sealed class FormatConfiguration() : LookupConfiguration<Format>("format", "format_id");
public sealed class AudienceConfiguration() : LookupConfiguration<Audience>("audience", "audience_id");
public sealed class BasedOnConfiguration() : LookupConfiguration<BasedOn>("based_on", "based_on_id");
public sealed class ProtagonistAgeConfiguration() : LookupConfiguration<ProtagonistAge>("protagonist_age", "protagonist_age_id");
public sealed class EndingConfiguration() : LookupConfiguration<Ending>("ending", "ending_id");
public sealed class TimePeriodConfiguration() : LookupConfiguration<TimePeriod>("time_period", "time_period_id");
public sealed class GenreConfiguration() : LookupConfiguration<Genre>("genre", "genre_id");
public sealed class ContentWarningConfiguration() : LookupConfiguration<ContentWarning>("content_warning", "content_warning_id")
{
    protected override void ConfigureMore(EntityTypeBuilder<ContentWarning> b) =>
        b.Property(x => x.DoesNotCount).HasColumnName("does_not_count");
}
public sealed class TagCategoryConfiguration() : LookupConfiguration<TagCategory>("tag_category", "tag_category_id");
