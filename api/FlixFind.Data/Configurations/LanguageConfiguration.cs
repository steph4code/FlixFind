using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class LanguageConfiguration : IEntityTypeConfiguration<Language>
{
    public void Configure(EntityTypeBuilder<Language> b)
    {
        b.ToTable("language");

        b.HasKey(x => x.Code);
        b.Property(x => x.Code).HasColumnName("code");
        b.Property(x => x.EnglishName).HasColumnName("english_name");
    }
}
