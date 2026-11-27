using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceMatchAttemptWithMatchFailure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tmdb_match_attempt",
                schema: "catalog");

            migrationBuilder.CreateTable(
                name: "tmdb_match_failure",
                schema: "catalog",
                columns: table => new
                {
                    imdb_id = table.Column<string>(type: "text", nullable: false),
                    attempted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tmdb_match_failure", x => x.imdb_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_tmdb_match_failure_attempted_at",
                schema: "catalog",
                table: "tmdb_match_failure",
                column: "attempted_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tmdb_match_failure",
                schema: "catalog");

            migrationBuilder.CreateTable(
                name: "tmdb_match_attempt",
                schema: "catalog",
                columns: table => new
                {
                    imdb_id = table.Column<string>(type: "text", nullable: false),
                    attempted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    error = table.Column<string>(type: "text", nullable: true),
                    media_type = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    tmdb_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tmdb_match_attempt", x => x.imdb_id);
                    table.CheckConstraint("ck_tmdb_match_attempt_media_type", "media_type IN ('movie', 'tv')");
                    table.CheckConstraint("ck_tmdb_match_attempt_status", "status IN ('matched', 'not_found', 'error')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_tmdb_match_attempt_status_attempted_at",
                schema: "catalog",
                table: "tmdb_match_attempt",
                columns: new[] { "status", "attempted_at" });
        }
    }
}
