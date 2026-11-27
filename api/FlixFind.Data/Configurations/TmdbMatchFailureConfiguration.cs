using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class TmdbMatchFailureConfiguration : IEntityTypeConfiguration<TmdbMatchFailure>
{
    public void Configure(EntityTypeBuilder<TmdbMatchFailure> b)
    {
        b.ToTable("tmdb_match_failure");

        b.HasKey(x => x.ImdbId);
        b.Property(x => x.ImdbId).HasColumnName("imdb_id");
        b.Property(x => x.AttemptedAt).HasColumnName("attempted_at");
        b.Property(x => x.Error).HasColumnName("error");

        b.HasIndex(x => x.AttemptedAt).HasDatabaseName("ix_tmdb_match_failure_attempted_at");
    }
}
