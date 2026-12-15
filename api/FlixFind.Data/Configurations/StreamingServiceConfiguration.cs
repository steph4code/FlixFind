using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FlixFind.Data.Configurations;

public sealed class StreamingServiceConfiguration : IEntityTypeConfiguration<StreamingService>
{
    public const string Schema = "avail";

    public void Configure(EntityTypeBuilder<StreamingService> b)
    {
        b.ToTable("streaming_service", Schema,
            t => t.HasCheckConstraint("ck_streaming_service_access_model", $"access_model IN ({AccessModelColumn.CheckList()})"));

        b.HasKey(x => x.ServiceId);
        // Ids are assigned by hand (populated manually), not generated.
        b.Property(x => x.ServiceId).HasColumnName("service_id").ValueGeneratedNever();
        b.Property(x => x.Slug).HasColumnName("slug");
        b.Property(x => x.Name).HasColumnName("name");
        b.Property(x => x.AccessModel).HasColumnName("access_model")
            .HasConversion(new ValueConverter<AccessModel, string>(
                v => v.ToDb(),
                v => AccessModelColumn.FromDb(v)));
        b.Property(x => x.LogoPath).HasColumnName("logo_path");
        b.Property(x => x.TmdbProviderIds).HasColumnName("tmdb_provider_ids");
        // No index: the table holds a few dozen rows, so a scan is instant. Add a GIN index if it ever grows.
        b.Property(x => x.CountryCodes).HasColumnName("country_codes").HasColumnType("text[]")
            .HasDefaultValueSql("'{}'");
        b.Property(x => x.SortOrder).HasColumnName("sort_order");

        b.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("uq_streaming_service_slug");

        b.HasData(StreamingServiceSeed.All);
    }
}
