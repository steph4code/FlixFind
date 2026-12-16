using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClassificationTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "classification_batches",
                schema: "catalog",
                table: "import_run",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "classification_failed",
                schema: "catalog",
                table: "import_run",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "classification_results",
                schema: "catalog",
                table: "import_run",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "classified",
                schema: "catalog",
                table: "import_run",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "embedded",
                schema: "catalog",
                table: "import_run",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "classification_batches",
                schema: "catalog",
                table: "import_run");

            migrationBuilder.DropColumn(
                name: "classification_failed",
                schema: "catalog",
                table: "import_run");

            migrationBuilder.DropColumn(
                name: "classification_results",
                schema: "catalog",
                table: "import_run");

            migrationBuilder.DropColumn(
                name: "classified",
                schema: "catalog",
                table: "import_run");

            migrationBuilder.DropColumn(
                name: "embedded",
                schema: "catalog",
                table: "import_run");
        }
    }
}
