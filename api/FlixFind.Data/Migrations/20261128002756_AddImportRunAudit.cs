using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddImportRunAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "created_by_run_id",
                schema: "catalog",
                table: "title",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "import_run",
                schema: "catalog",
                columns: table => new
                {
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    finished_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    row_limit = table.Column<int>(type: "integer", nullable: true),
                    min_votes = table.Column<int>(type: "integer", nullable: false),
                    matched = table.Column<long>(type: "bigint", nullable: false),
                    not_found = table.Column<long>(type: "bigint", nullable: false),
                    errors = table.Column<long>(type: "bigint", nullable: false),
                    inserted = table.Column<long>(type: "bigint", nullable: false),
                    updated = table.Column<long>(type: "bigint", nullable: false),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    files = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_run", x => x.run_id);
                    table.CheckConstraint("ck_import_run_status", "status IN ('running','succeeded','failed')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_title_created_by_run",
                schema: "catalog",
                table: "title",
                column: "created_by_run_id");

            migrationBuilder.CreateIndex(
                name: "ix_import_run_started_at",
                schema: "catalog",
                table: "import_run",
                column: "started_at");

            migrationBuilder.AddForeignKey(
                name: "fk_title_created_by_run",
                schema: "catalog",
                table: "title",
                column: "created_by_run_id",
                principalSchema: "catalog",
                principalTable: "import_run",
                principalColumn: "run_id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_title_created_by_run",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropTable(
                name: "import_run",
                schema: "catalog");

            migrationBuilder.DropIndex(
                name: "ix_title_created_by_run",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropColumn(
                name: "created_by_run_id",
                schema: "catalog",
                table: "title");
        }
    }
}
