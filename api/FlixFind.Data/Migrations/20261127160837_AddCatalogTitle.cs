using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogTitle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");

            migrationBuilder.CreateTable(
                name: "country",
                schema: "catalog",
                columns: table => new
                {
                    code = table.Column<string>(type: "char(2)", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    region = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_country", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "language",
                schema: "catalog",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    english_name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_language", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "title",
                schema: "catalog",
                columns: table => new
                {
                    title_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    kind = table.Column<string>(type: "text", nullable: false),
                    tmdb_id = table.Column<int>(type: "integer", nullable: false),
                    imdb_id = table.Column<string>(type: "text", nullable: false),
                    wikidata_id = table.Column<string>(type: "text", nullable: true),
                    display_title = table.Column<string>(type: "text", nullable: false),
                    original_title = table.Column<string>(type: "text", nullable: false),
                    original_language = table.Column<string>(type: "text", nullable: false),
                    origin_countries = table.Column<string[]>(type: "text[]", nullable: false),
                    overview = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    is_limited_series = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    release_date = table.Column<DateOnly>(type: "date", nullable: true),
                    last_air_date = table.Column<DateOnly>(type: "date", nullable: true),
                    runtime_minutes = table.Column<int>(type: "integer", nullable: true),
                    season_count = table.Column<short>(type: "smallint", nullable: true),
                    episode_count = table.Column<int>(type: "integer", nullable: true),
                    poster_path = table.Column<string>(type: "text", nullable: true),
                    backdrop_path = table.Column<string>(type: "text", nullable: true),
                    imdb_rating = table.Column<decimal>(type: "numeric(3,1)", nullable: true),
                    imdb_votes = table.Column<int>(type: "integer", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_title", x => x.title_id);
                    table.CheckConstraint("ck_origin", "cardinality(origin_countries) >= 1");
                    table.CheckConstraint("ck_status_by_kind", "(kind = 'movie' AND status = 'released') OR (kind = 'tv' AND status IN ('ongoing','ended','canceled'))");
                    table.CheckConstraint("ck_title_kind", "kind IN ('movie','tv')");
                    table.CheckConstraint("ck_tv_cols", "kind = 'tv' OR (NOT is_limited_series AND season_count IS NULL AND episode_count IS NULL)");
                    table.ForeignKey(
                        name: "fk_title_original_language",
                        column: x => x.original_language,
                        principalSchema: "catalog",
                        principalTable: "language",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_title_origin",
                schema: "catalog",
                table: "title",
                column: "origin_countries")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_title_original_language",
                schema: "catalog",
                table: "title",
                column: "original_language");

            migrationBuilder.CreateIndex(
                name: "ix_title_wikidata",
                schema: "catalog",
                table: "title",
                column: "wikidata_id",
                filter: "wikidata_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "uq_title_imdb",
                schema: "catalog",
                table: "title",
                column: "imdb_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_title_tmdb",
                schema: "catalog",
                table: "title",
                columns: new[] { "kind", "tmdb_id" },
                unique: true);

            // Expression indexes EF can't model. The extension is left in place on Down.
            migrationBuilder.Sql("CREATE INDEX ix_title_display_trgm ON catalog.title USING gin (lower(display_title) gin_trgm_ops);");
            migrationBuilder.Sql("CREATE INDEX ix_title_original_trgm ON catalog.title USING gin (lower(original_title) gin_trgm_ops);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS catalog.ix_title_display_trgm;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS catalog.ix_title_original_trgm;");

            migrationBuilder.DropTable(
                name: "country",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "title",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "language",
                schema: "catalog");
        }
    }
}
