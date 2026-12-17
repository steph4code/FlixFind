using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class SearchRunConfiguration : IEntityTypeConfiguration<SearchRun>
{
    public void Configure(EntityTypeBuilder<SearchRun> b)
    {
        b.ToTable("search_run");

        b.HasKey(x => x.RunId).HasName("pk_search_run");
        b.Property(x => x.RunId).HasColumnName("run_id").ValueGeneratedNever();
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Country).HasColumnName("country");
        b.Property(x => x.Page).HasColumnName("page");
        b.Property(x => x.SearchText).HasColumnName("search_text");
        b.Property(x => x.DurationMs).HasColumnName("duration_ms");
        b.Property(x => x.Intent).HasColumnName("intent").HasColumnType("jsonb");
        b.Property(x => x.References).HasColumnName("reference_titles").HasColumnType("jsonb");
        b.Property(x => x.Taste).HasColumnName("taste").HasColumnType("jsonb");
        b.Property(x => x.Results).HasColumnName("results").HasColumnType("jsonb");
        b.Property(x => x.WhyCall).HasColumnName("why_call").HasColumnType("jsonb");

        // A debug log should not block deleting an account: the row stays, without the person.
        b.HasOne<User>().WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_search_run_user")
            .OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.CreatedAt).HasDatabaseName("ix_search_run_created_at");
    }
}
