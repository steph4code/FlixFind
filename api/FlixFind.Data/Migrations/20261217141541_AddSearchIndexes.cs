using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_title_about_events",
                schema: "catalog",
                table: "title",
                column: "about_events")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_title_about_people",
                schema: "catalog",
                table: "title",
                column: "about_people")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_title_about_places",
                schema: "catalog",
                table: "title",
                column: "about_places")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_title_about_subjects",
                schema: "catalog",
                table: "title",
                column: "about_subjects")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_title_embedding",
                schema: "catalog",
                table: "title",
                column: "embedding")
                .Annotation("Npgsql:IndexMethod", "hnsw")
                .Annotation("Npgsql:IndexOperators", new[] { "halfvec_cosine_ops" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_title_about_events",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropIndex(
                name: "ix_title_about_people",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropIndex(
                name: "ix_title_about_places",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropIndex(
                name: "ix_title_about_subjects",
                schema: "catalog",
                table: "title");

            migrationBuilder.DropIndex(
                name: "ix_title_embedding",
                schema: "catalog",
                table: "title");
        }
    }
}
