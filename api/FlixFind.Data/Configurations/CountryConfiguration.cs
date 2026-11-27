using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> b)
    {
        b.ToTable("country");

        b.HasKey(x => x.Code);
        b.Property(x => x.Code).HasColumnName("code").HasColumnType("char(2)");
        b.Property(x => x.Name).HasColumnName("name");
        b.Property(x => x.Region).HasColumnName("region");
    }
}
