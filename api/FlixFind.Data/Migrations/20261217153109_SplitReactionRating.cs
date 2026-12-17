using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class SplitReactionRating : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_user_title_reaction_reaction",
                schema: "account",
                table: "user_title_reaction");

            migrationBuilder.AddColumn<bool>(
                name: "did_not_finish",
                schema: "account",
                table: "user_title_reaction",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "is_favorite",
                schema: "account",
                table: "user_title_reaction",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "rating",
                schema: "account",
                table: "user_title_reaction",
                type: "text",
                nullable: true);

            // Carry over what people already said. "Did not watch" has no place in the new shape, so those rows go.
            migrationBuilder.Sql("""
                DELETE FROM account.user_title_reaction WHERE reaction = 'did_not_watch';
                UPDATE account.user_title_reaction
                SET rating = CASE WHEN reaction = 'did_not_finish' THEN NULL ELSE reaction END,
                    did_not_finish = (reaction = 'did_not_finish');
                """);

            migrationBuilder.DropColumn(
                name: "reaction",
                schema: "account",
                table: "user_title_reaction");

            migrationBuilder.CreateIndex(
                name: "ix_user_title_reaction_favorite",
                schema: "account",
                table: "user_title_reaction",
                column: "user_id",
                filter: "is_favorite");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_title_reaction_favorite_liked",
                schema: "account",
                table: "user_title_reaction",
                sql: "NOT is_favorite OR rating = 'liked'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_title_reaction_rating",
                schema: "account",
                table: "user_title_reaction",
                sql: "rating IN ('liked','okay','disliked')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_title_reaction_says_something",
                schema: "account",
                table: "user_title_reaction",
                sql: "rating IS NOT NULL OR did_not_finish");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_user_title_reaction_favorite",
                schema: "account",
                table: "user_title_reaction");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_title_reaction_favorite_liked",
                schema: "account",
                table: "user_title_reaction");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_title_reaction_rating",
                schema: "account",
                table: "user_title_reaction");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_title_reaction_says_something",
                schema: "account",
                table: "user_title_reaction");

            migrationBuilder.AddColumn<string>(
                name: "reaction",
                schema: "account",
                table: "user_title_reaction",
                type: "text",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE account.user_title_reaction
                SET reaction = COALESCE(rating, 'did_not_finish');
                """);

            migrationBuilder.AlterColumn<string>(
                name: "reaction",
                schema: "account",
                table: "user_title_reaction",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "did_not_finish",
                schema: "account",
                table: "user_title_reaction");

            migrationBuilder.DropColumn(
                name: "is_favorite",
                schema: "account",
                table: "user_title_reaction");

            migrationBuilder.DropColumn(
                name: "rating",
                schema: "account",
                table: "user_title_reaction");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_title_reaction_reaction",
                schema: "account",
                table: "user_title_reaction",
                sql: "reaction IN ('liked','okay','disliked','did_not_finish','did_not_watch')");
        }
    }
}
