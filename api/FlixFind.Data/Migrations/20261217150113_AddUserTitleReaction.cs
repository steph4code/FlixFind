using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserTitleReaction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "user_title_reaction",
                schema: "account",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    title_id = table.Column<long>(type: "bigint", nullable: false),
                    reaction = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_title_reaction", x => new { x.user_id, x.title_id });
                    table.CheckConstraint("ck_user_title_reaction_reaction", "reaction IN ('liked','okay','disliked','did_not_finish','did_not_watch')");
                    table.ForeignKey(
                        name: "fk_user_title_reaction_title",
                        column: x => x.title_id,
                        principalSchema: "catalog",
                        principalTable: "title",
                        principalColumn: "title_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_title_reaction_user",
                        column: x => x.user_id,
                        principalSchema: "account",
                        principalTable: "user",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_user_title_reaction_title",
                schema: "account",
                table: "user_title_reaction",
                column: "title_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_title_reaction",
                schema: "account");
        }
    }
}
