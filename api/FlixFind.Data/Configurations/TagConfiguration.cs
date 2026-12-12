using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FlixFind.Data.Configurations;

public sealed class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> b)
    {
        b.ToTable("tag", t => t.HasCheckConstraint("ck_tag_type", $"tag_type IN ({TagTypeColumn.CheckList()})"));

        b.HasKey(x => x.TagId);
        // Ids are assigned by hand (populated manually), not generated.
        b.Property(x => x.TagId).HasColumnName("tag_id").ValueGeneratedNever();
        b.Property(x => x.Slug).HasColumnName("slug");
        b.Property(x => x.TagType).HasColumnName("tag_type")
            .HasConversion(new ValueConverter<TagType, string>(
                v => v.ToDb(),
                v => TagTypeColumn.FromDb(v)));
        b.Property(x => x.Label).HasColumnName("label");
        b.Property(x => x.Description).HasColumnName("description");
        b.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue((short)0);
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);

        b.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("uq_tag_slug");
        b.HasIndex(x => new { x.TagType, x.SortOrder }).HasDatabaseName("ix_tag_type_sort");
    }
}
