using System.Linq.Expressions;
using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FlixFind.Data.Configurations;

public sealed class TitleConfiguration : IEntityTypeConfiguration<Title>
{
    public void Configure(EntityTypeBuilder<Title> b)
    {
        b.ToTable("title", t =>
        {
            t.HasCheckConstraint("ck_title_kind", "kind IN ('movie','tv')");
            t.HasCheckConstraint("ck_status_by_kind",
                "(kind = 'movie' AND status = 'released') OR (kind = 'tv' AND status IN ('ongoing','ended','canceled'))");
            t.HasCheckConstraint("ck_tv_cols",
                "kind = 'tv' OR (NOT is_limited_series AND season_count IS NULL AND episode_count IS NULL)");
            t.HasCheckConstraint("ck_origin", "cardinality(origin_countries) >= 1");
            t.HasCheckConstraint("ck_title_embedding_model", "(embedding IS NULL) = (embedding_model IS NULL)");
        });

        b.HasKey(x => x.TitleId);
        b.Property(x => x.TitleId).HasColumnName("title_id").UseIdentityAlwaysColumn();

        b.Property(x => x.Kind).HasColumnName("kind")
            .HasConversion(new ValueConverter<Kind, string>(
                v => v == Kind.Movie ? "movie" : "tv",
                v => v == "movie" ? Kind.Movie : Kind.Tv));
        b.Property(x => x.TmdbId).HasColumnName("tmdb_id");
        b.Property(x => x.ImdbId).HasColumnName("imdb_id");
        b.Property(x => x.WikidataId).HasColumnName("wikidata_id");
        b.Property(x => x.DisplayTitle).HasColumnName("display_title");
        b.Property(x => x.OriginalTitle).HasColumnName("original_title");
        b.Property(x => x.OriginalLanguage).HasColumnName("original_language");
        b.Property(x => x.OriginCountries).HasColumnName("origin_countries").HasColumnType("text[]");
        b.Property(x => x.Overview).HasColumnName("overview");
        b.Property(x => x.SearchOverview).HasColumnName("search_overview");
        b.Property(x => x.Tagline).HasColumnName("tagline");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.IsLimitedSeries).HasColumnName("is_limited_series").HasDefaultValue(false);
        b.Property(x => x.ReleaseDate).HasColumnName("release_date");
        b.Property(x => x.LastAirDate).HasColumnName("last_air_date");
        b.Property(x => x.RuntimeMinutes).HasColumnName("runtime_minutes");
        b.Property(x => x.SeasonCount).HasColumnName("season_count");
        b.Property(x => x.EpisodeCount).HasColumnName("episode_count");
        b.Property(x => x.PosterPath).HasColumnName("poster_path");
        b.Property(x => x.BackdropPath).HasColumnName("backdrop_path");
        b.Property(x => x.ImdbRating).HasColumnName("imdb_rating").HasColumnType("numeric(3,1)");
        b.Property(x => x.ImdbVotes).HasColumnName("imdb_votes");
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        MapTextArray(b, x => x.StoryElements, "story_elements");
        MapTextArray(b, x => x.AboutPeople, "about_people");
        MapTextArray(b, x => x.AboutEvents, "about_events");
        MapTextArray(b, x => x.AboutPlaces, "about_places");
        MapTextArray(b, x => x.AboutSubjects, "about_subjects");
        b.Property(x => x.Embedding).HasColumnName("embedding").HasColumnType("halfvec(1024)");
        b.Property(x => x.EmbeddingModel).HasColumnName("embedding_model");
        b.Property(x => x.TmdbEnrichedAt).HasColumnName("tmdb_enriched_at").HasColumnType("timestamptz");

        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.Property(x => x.CreatedByRunId).HasColumnName("created_by_run_id");
        b.HasIndex(x => x.CreatedByRunId).HasDatabaseName("ix_title_created_by_run");
        b.HasOne<ImportRun>().WithMany()
            .HasForeignKey(x => x.CreatedByRunId)
            .HasConstraintName("fk_title_created_by_run")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.Kind, x.TmdbId }).IsUnique().HasDatabaseName("uq_title_tmdb");
        b.HasIndex(x => x.ImdbId).IsUnique().HasDatabaseName("uq_title_imdb");
        b.HasIndex(x => x.WikidataId).HasDatabaseName("ix_title_wikidata").HasFilter("wikidata_id IS NOT NULL");
        b.HasIndex(x => x.OriginCountries).HasDatabaseName("ix_title_origin").HasMethod("gin");

        // Search filters on the Wikipedia-named arrays (GIN) and ranks by embedding (HNSW, cosine).
        b.HasIndex(x => x.AboutPeople).HasDatabaseName("ix_title_about_people").HasMethod("gin");
        b.HasIndex(x => x.AboutEvents).HasDatabaseName("ix_title_about_events").HasMethod("gin");
        b.HasIndex(x => x.AboutPlaces).HasDatabaseName("ix_title_about_places").HasMethod("gin");
        b.HasIndex(x => x.AboutSubjects).HasDatabaseName("ix_title_about_subjects").HasMethod("gin");
        b.HasIndex(x => x.Embedding).HasDatabaseName("ix_title_embedding")
            .HasMethod("hnsw").HasOperators("halfvec_cosine_ops");

        b.HasOne<Language>().WithMany()
            .HasForeignKey(x => x.OriginalLanguage)
            .HasConstraintName("fk_title_original_language")
            .OnDelete(DeleteBehavior.Restrict);

        // Classification lookups: nullable until the title is classified. Each is filtered on, so each is indexed.
        MapLookup<Format>(b, nameof(Title.FormatId), "format_id", "format");
        MapLookup<Audience>(b, nameof(Title.AudienceId), "audience_id", "audience");
        MapLookup<BasedOn>(b, nameof(Title.BasedOnId), "based_on_id", "based_on");
        MapLookup<ProtagonistAge>(b, nameof(Title.ProtagonistAgeId), "protagonist_age_id", "protagonist_age");
        MapLookup<Ending>(b, nameof(Title.EndingId), "ending_id", "ending");
        MapLookup<TimePeriod>(b, nameof(Title.TimePeriodId), "time_period_id", "time_period");
    }

    private static void MapTextArray(
        EntityTypeBuilder<Title> b, Expression<Func<Title, string[]>> property, string column) =>
        b.Property(property).HasColumnName(column).HasColumnType("text[]").HasDefaultValueSql("'{}'");

    private static void MapLookup<TLookup>(
        EntityTypeBuilder<Title> b, string key, string column, string name)
        where TLookup : LookupEntry
    {
        b.Property(key).HasColumnName(column);
        b.HasIndex(key).HasDatabaseName($"ix_title_{name}");
        b.HasOne<TLookup>().WithMany()
            .HasForeignKey(key)
            .HasConstraintName($"fk_title_{name}")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
