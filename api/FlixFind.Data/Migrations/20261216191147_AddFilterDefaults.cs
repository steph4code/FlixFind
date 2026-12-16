using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFilterDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<short>(
                name: "default_min_rating",
                schema: "account",
                table: "user",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "default_min_votes",
                schema: "account",
                table: "user",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "user_default_exclusion",
                schema: "account",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    content_warning_id = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_default_exclusion", x => new { x.user_id, x.content_warning_id });
                    table.ForeignKey(
                        name: "fk_user_default_exclusion_user",
                        column: x => x.user_id,
                        principalSchema: "account",
                        principalTable: "user",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_default_exclusion_warning",
                        column: x => x.content_warning_id,
                        principalSchema: "catalog",
                        principalTable: "content_warning",
                        principalColumn: "content_warning_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_default_min_rating",
                schema: "account",
                table: "user",
                sql: "default_min_rating BETWEEN 1 AND 10");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_default_min_votes",
                schema: "account",
                table: "user",
                sql: "default_min_votes > 0");

            migrationBuilder.CreateIndex(
                name: "ix_user_default_exclusion_warning",
                schema: "account",
                table: "user_default_exclusion",
                column: "content_warning_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_default_exclusion",
                schema: "account");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_default_min_rating",
                schema: "account",
                table: "user");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_default_min_votes",
                schema: "account",
                table: "user");

            migrationBuilder.DropColumn(
                name: "default_min_rating",
                schema: "account",
                table: "user");

            migrationBuilder.DropColumn(
                name: "default_min_votes",
                schema: "account",
                table: "user");
        }
    }
}
