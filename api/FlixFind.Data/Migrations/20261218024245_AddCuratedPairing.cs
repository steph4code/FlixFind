using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCuratedPairing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "curated_pairing",
                schema: "catalog",
                columns: table => new
                {
                    pairing_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    liked_title_id = table.Column<long>(type: "bigint", nullable: false),
                    recommended_title_id = table.Column<long>(type: "bigint", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_curated_pairing", x => x.pairing_id);
                    table.CheckConstraint("ck_curated_pairing_distinct", "liked_title_id <> recommended_title_id");
                    table.ForeignKey(
                        name: "fk_curated_pairing_liked_title",
                        column: x => x.liked_title_id,
                        principalSchema: "catalog",
                        principalTable: "title",
                        principalColumn: "title_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_curated_pairing_recommended_title",
                        column: x => x.recommended_title_id,
                        principalSchema: "catalog",
                        principalTable: "title",
                        principalColumn: "title_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_curated_pairing_recommended_title",
                schema: "catalog",
                table: "curated_pairing",
                column: "recommended_title_id");

            migrationBuilder.CreateIndex(
                name: "uq_curated_pairing",
                schema: "catalog",
                table: "curated_pairing",
                columns: new[] { "liked_title_id", "recommended_title_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "curated_pairing",
                schema: "catalog");
        }
    }
}
