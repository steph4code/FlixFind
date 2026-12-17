using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchRun : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "search_run",
                schema: "catalog",
                columns: table => new
                {
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: true),
                    country = table.Column<string>(type: "text", nullable: true),
                    page = table.Column<int>(type: "integer", nullable: false),
                    search_text = table.Column<string>(type: "text", nullable: false),
                    duration_ms = table.Column<int>(type: "integer", nullable: false),
                    intent = table.Column<string>(type: "jsonb", nullable: false),
                    reference_titles = table.Column<string>(type: "jsonb", nullable: false),
                    taste = table.Column<string>(type: "jsonb", nullable: true),
                    results = table.Column<string>(type: "jsonb", nullable: false),
                    why_call = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_search_run", x => x.run_id);
                    table.ForeignKey(
                        name: "fk_search_run_user",
                        column: x => x.user_id,
                        principalSchema: "account",
                        principalTable: "user",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_search_run_created_at",
                schema: "catalog",
                table: "search_run",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "IX_search_run_user_id",
                schema: "catalog",
                table: "search_run",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "search_run",
                schema: "catalog");
        }
    }
}
