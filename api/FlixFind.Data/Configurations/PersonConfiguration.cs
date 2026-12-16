using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> b)
    {
        b.ToTable("person");

        b.HasKey(x => x.PersonId);
        b.Property(x => x.PersonId).HasColumnName("person_id").UseIdentityAlwaysColumn();
        b.Property(x => x.TmdbPersonId).HasColumnName("tmdb_person_id");
        b.Property(x => x.Name).HasColumnName("name");
        b.Property(x => x.KnownForDepartment).HasColumnName("known_for_department");
        b.Property(x => x.ProfilePath).HasColumnName("profile_path");

        b.HasIndex(x => x.TmdbPersonId).IsUnique().HasDatabaseName("uq_person_tmdb");
    }
}
