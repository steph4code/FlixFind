using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWatchlistSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_watchlist_item_user_added",
                schema: "account",
                table: "watchlist_item");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "account",
                table: "watchlist_item",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "account",
                table: "watchlist_item",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "source",
                schema: "account",
                table: "watchlist_item",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_watchlist_item_user_added",
                schema: "account",
                table: "watchlist_item",
                columns: new[] { "user_id", "added_at" },
                descending: new[] { false, true },
                filter: "NOT is_deleted");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_watchlist_item_user_added",
                schema: "account",
                table: "watchlist_item");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "account",
                table: "watchlist_item");

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "account",
                table: "watchlist_item");

            migrationBuilder.DropColumn(
                name: "source",
                schema: "account",
                table: "watchlist_item");

            migrationBuilder.CreateIndex(
                name: "ix_watchlist_item_user_added",
                schema: "account",
                table: "watchlist_item",
                columns: new[] { "user_id", "added_at" },
                descending: new[] { false, true });
        }
    }
}
