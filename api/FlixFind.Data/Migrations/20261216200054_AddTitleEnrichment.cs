using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Pgvector;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTitleEnrichment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A row now means "present". Rows that said "checked and absent" must go, or they would flip to present.
            migrationBuilder.Sql("DELETE FROM catalog.title_content_warning WHERE NOT is_present;");

            migrationBuilder.DropIndex(
                name: "ix_title_content_warning_present",
                schema: "catalog",
                table: "title_content_warning");

            migrationBuilder.DropColumn(
                name: "is_present",
                schema: "catalog",
                table: "title_content_warning");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.AddColumn<string[]>(
                name: "about_events",
                schema: "catalog",
                table: "title",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<string[]>(
                name: "about_people",
                schema: "catalog",
                table: "title",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<string[]>(
                name: "about_places",
                schema: "catalog",
                table: "title",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<string[]>(
                name: "about_subjects",
                schema: "catalog",
                table: "title",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<HalfVector>(
                name: "embedding",
                schema: "catalog",
                table: "title",
                type: "halfvec(1024)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "embedding_model",
                schema: "catalog",
                table: "title",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "story_elements",
                schema: "catalog",
                table: "title",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.CreateTable(
                name: "person",
                schema: "catalog",
                columns: table => new
                {
                    person_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    tmdb_person_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    known_for_department = table.Column<string>(type: "text", nullable: true),
                    profile_path = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_person", x => x.person_id);
                });

            migrationBuilder.CreateTable(
                name: "title_age_rating",
                schema: "catalog",
                columns: table => new
                {
                    title_id = table.Column<long>(type: "bigint", nullable: false),
                    country = table.Column<string>(type: "char(2)", nullable: false),
                    raw_rating = table.Column<string>(type: "text", nullable: false),
                    min_age = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_title_age_rating", x => new { x.title_id, x.country });
                    table.ForeignKey(
                        name: "fk_title_age_rating_country",
                        column: x => x.country,
                        principalSchema: "catalog",
                        principalTable: "country",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_title_age_rating_title",
                        column: x => x.title_id,
                        principalSchema: "catalog",
                        principalTable: "title",
                        principalColumn: "title_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "title_provider",
                schema: "avail",
                columns: table => new
                {
                    title_id = table.Column<long>(type: "bigint", nullable: false),
                    country = table.Column<string>(type: "char(2)", nullable: false),
                    service_id = table.Column<short>(type: "smallint", nullable: false),
                    first_seen = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_title_provider", x => new { x.title_id, x.country, x.service_id });
                    table.ForeignKey(
                        name: "fk_title_provider_country",
                        column: x => x.country,
                        principalSchema: "catalog",
                        principalTable: "country",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_title_provider_service",
                        column: x => x.service_id,
                        principalSchema: "avail",
                        principalTable: "streaming_service",
                        principalColumn: "service_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_title_provider_title",
                        column: x => x.title_id,
                        principalSchema: "catalog",
                        principalTable: "title",
                        principalColumn: "title_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "title_credit",
                schema: "catalog",
                columns: table => new
                {
                    title_id = table.Column<long>(type: "bigint", nullable: false),
                    person_id = table.Column<long>(type: "bigint", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    character = table.Column<string>(type: "text", nullable: true),
                    billing_order = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_title_credit", x => new { x.title_id, x.person_id, x.role });
                    table.CheckConstraint("ck_title_credit_role", "role IN ('director','creator','writer','cast')");
                    table.ForeignKey(
                        name: "fk_title_credit_person",
                        column: x => x.person_id,
                        principalSchema: "catalog",
                        principalTable: "person",
                        principalColumn: "person_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_title_credit_title",
                        column: x => x.title_id,
                        principalSchema: "catalog",
                        principalTable: "title",
                        principalColumn: "title_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_title_content_warning_warning",
                schema: "catalog",
                table: "title_content_warning",
                column: "content_warning_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_title_embedding_model",
                schema: "catalog",
                table: "title",
                sql: "(embedding IS NULL) = (embedding_model IS NULL)");

            migrationBuilder.CreateIndex(
                name: "uq_person_tmdb",
                schema: "catalog",
                table: "person",
                column: "tmdb_person_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_title_age_rating_country_age",
                schema: "catalog",
                table: "title_age_rating",
                columns: new[] { "country", "min_age" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_person",
                schema: "catalog",
                table: "title_credit",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "ix_title_provider_country_service",
                schema: "avail",
                table: "title_provider",
                columns: new[] { "country", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_title_provider_service_id",
                schema: "avail",
                table: "title_provider",
                column: "service_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "title_age_rating",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "title_credit",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "title_provider",
                schema: "avail");

            migrationBuilder.DropTable(
                name: "person",
                schema: "catalog");

            migrationBuilder.DropIndex(
                name: "ix_title_content_warning_warning",
                schema: "catalog",
                table: "title_content_warning");

            migrationBuilder.DropCheckConstraint(
                name: "ck_title_embedding_model",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropColumn(
                name: "about_events",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropColumn(
                name: "about_people",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropColumn(
                name: "about_places",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropColumn(
                name: "about_subjects",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropColumn(
                name: "embedding",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropColumn(
                name: "embedding_model",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropColumn(
                name: "story_elements",
                schema: "catalog",
                table: "title");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.AddColumn<bool>(
                name: "is_present",
                schema: "catalog",
                table: "title_content_warning",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_title_content_warning_present",
                schema: "catalog",
                table: "title_content_warning",
                column: "content_warning_id",
                filter: "is_present");
        }
    }
}
