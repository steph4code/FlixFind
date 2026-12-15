using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class MergePreferencesIntoUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "home_country",
                schema: "account",
                table: "user",
                type: "char(2)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "preferences_saved_at",
                schema: "account",
                table: "user",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "subtitles",
                schema: "account",
                table: "user",
                type: "text",
                nullable: false,
                defaultValueSql: "'any'");

            // Keep what people already saved. Moods and notes are per-run answers and are dropped.
            migrationBuilder.Sql("""
                UPDATE account."user" u
                SET subtitles = p.subtitles, preferences_saved_at = p.updated_at
                FROM account.user_preference p
                WHERE p.user_id = u.user_id
                """);

            migrationBuilder.DropTable(
                name: "user_mood",
                schema: "account");

            migrationBuilder.DropTable(
                name: "user_preference",
                schema: "account");

            migrationBuilder.CreateIndex(
                name: "ix_user_home_country",
                schema: "account",
                table: "user",
                column: "home_country");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_subtitles",
                schema: "account",
                table: "user",
                sql: "subtitles IN ('any','english')");

            migrationBuilder.AddForeignKey(
                name: "fk_user_home_country",
                schema: "account",
                table: "user",
                column: "home_country",
                principalSchema: "catalog",
                principalTable: "country",
                principalColumn: "code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_user_home_country",
                schema: "account",
                table: "user");

            migrationBuilder.DropIndex(
                name: "ix_user_home_country",
                schema: "account",
                table: "user");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_subtitles",
                schema: "account",
                table: "user");

            migrationBuilder.DropColumn(
                name: "home_country",
                schema: "account",
                table: "user");

            migrationBuilder.DropColumn(
                name: "preferences_saved_at",
                schema: "account",
                table: "user");

            migrationBuilder.DropColumn(
                name: "subtitles",
                schema: "account",
                table: "user");

            migrationBuilder.CreateTable(
                name: "user_mood",
                schema: "account",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    tag_id = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_mood", x => new { x.user_id, x.tag_id });
                    table.ForeignKey(
                        name: "fk_user_mood_tag",
                        column: x => x.tag_id,
                        principalSchema: "catalog",
                        principalTable: "tag",
                        principalColumn: "tag_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_mood_user",
                        column: x => x.user_id,
                        principalSchema: "account",
                        principalTable: "user",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_preference",
                schema: "account",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    notes = table.Column<string>(type: "character varying(280)", maxLength: 280, nullable: true),
                    subtitles = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_preference", x => x.user_id);
                    table.CheckConstraint("ck_user_preference_subtitles", "subtitles IN ('any','english')");
                    table.ForeignKey(
                        name: "fk_user_preference_user",
                        column: x => x.user_id,
                        principalSchema: "account",
                        principalTable: "user",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_user_mood_tag",
                schema: "account",
                table: "user_mood",
                column: "tag_id");
        }
    }
}
