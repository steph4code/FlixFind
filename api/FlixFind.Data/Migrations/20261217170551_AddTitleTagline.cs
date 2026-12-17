using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTitleTagline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tagline",
                schema: "catalog",
                table: "title",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "tagline",
                schema: "catalog",
                table: "title");
        }
    }
}
