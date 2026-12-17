using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class ImportRunConfiguration : IEntityTypeConfiguration<ImportRun>
{
    public void Configure(EntityTypeBuilder<ImportRun> b)
    {
        b.ToTable("import_run", t =>
            t.HasCheckConstraint("ck_import_run_status", "status IN ('running','succeeded','failed')"));

        b.HasKey(x => x.RunId);
        b.Property(x => x.RunId).HasColumnName("run_id").ValueGeneratedNever();
        b.Property(x => x.StartedAt).HasColumnName("started_at").HasColumnType("timestamptz");
        b.Property(x => x.FinishedAt).HasColumnName("finished_at").HasColumnType("timestamptz");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.RowLimit).HasColumnName("row_limit");
        b.Property(x => x.MinVotes).HasColumnName("min_votes");
        b.Property(x => x.Matched).HasColumnName("matched");
        b.Property(x => x.NotFound).HasColumnName("not_found");
        b.Property(x => x.Errors).HasColumnName("errors");
        b.Property(x => x.Inserted).HasColumnName("inserted");
        b.Property(x => x.Updated).HasColumnName("updated");
        b.Property(x => x.Classified).HasColumnName("classified");
        b.Property(x => x.ClassificationFailed).HasColumnName("classification_failed");
        b.Property(x => x.Embedded).HasColumnName("embedded");
        b.Property(x => x.ErrorMessage).HasColumnName("error_message");

        b.OwnsMany(x => x.Files, f =>
        {
            f.ToJson("files");
            f.Property(x => x.File).HasJsonPropertyName("file");
            f.Property(x => x.Etag).HasJsonPropertyName("etag");
            f.Property(x => x.Action).HasJsonPropertyName("action");
            f.Property(x => x.Rows).HasJsonPropertyName("rows");
        });

        b.OwnsMany(x => x.ClassificationBatches, c =>
        {
            c.ToJson("classification_batches");
            c.Property(x => x.ExternalId).HasJsonPropertyName("externalId");
            c.Property(x => x.Kind).HasJsonPropertyName("kind");
            c.Property(x => x.Model).HasJsonPropertyName("model");
            c.Property(x => x.TitleIds).HasJsonPropertyName("titleIds");
            c.Property(x => x.PromptVersion).HasJsonPropertyName("promptVersion");
            c.Property(x => x.Status).HasJsonPropertyName("status");
            c.Property(x => x.EndedAt).HasJsonPropertyName("endedAt");
        });

        b.OwnsMany(x => x.ClassificationResults, c =>
        {
            c.ToJson("classification_results");
            c.Property(x => x.TitleId).HasJsonPropertyName("titleId");
            c.Property(x => x.Kind).HasJsonPropertyName("kind");
            c.Property(x => x.BatchId).HasJsonPropertyName("batchId");
            c.Property(x => x.Status).HasJsonPropertyName("status");
            c.Property(x => x.Model).HasJsonPropertyName("model");
            c.Property(x => x.Error).HasJsonPropertyName("error");
            c.Property(x => x.RefusalCategory).HasJsonPropertyName("refusalCategory");
            c.Property(x => x.MissingVocabulary).HasJsonPropertyName("missingVocabulary");
            c.Property(x => x.Uncertain).HasJsonPropertyName("uncertain");
            c.Property(x => x.Knowledge).HasJsonPropertyName("knowledge");
            c.Property(x => x.PromptVersion).HasJsonPropertyName("promptVersion");
            c.Property(x => x.Issues).HasJsonPropertyName("issues");
            c.OwnsMany(x => x.Warnings, w =>
            {
                w.Property(x => x.Slug).HasJsonPropertyName("slug");
                w.Property(x => x.Status).HasJsonPropertyName("status");
                w.Property(x => x.Note).HasJsonPropertyName("note");
                w.Property(x => x.Source).HasJsonPropertyName("source");
            });
        });

        b.HasIndex(x => x.StartedAt).HasDatabaseName("ix_import_run_started_at");
    }
}
