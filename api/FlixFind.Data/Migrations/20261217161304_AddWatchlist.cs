using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWatchlist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "watchlist_item",
                schema: "account",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    title_id = table.Column<long>(type: "bigint", nullable: false),
                    added_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_watchlist_item", x => new { x.user_id, x.title_id });
                    table.ForeignKey(
                        name: "fk_watchlist_item_title",
                        column: x => x.title_id,
                        principalSchema: "catalog",
                        principalTable: "title",
                        principalColumn: "title_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_watchlist_item_user",
                        column: x => x.user_id,
                        principalSchema: "account",
                        principalTable: "user",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_watchlist_item_title",
                schema: "account",
                table: "watchlist_item",
                column: "title_id");

            migrationBuilder.CreateIndex(
                name: "ix_watchlist_item_user_added",
                schema: "account",
                table: "watchlist_item",
                columns: new[] { "user_id", "added_at" },
                descending: new[] { false, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "watchlist_item",
                schema: "account");
        }
    }
}
