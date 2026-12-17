using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAgeRatingLookup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Nothing has written to title_age_rating yet, and its rows can't be mapped to the new lookup, so start empty.
            migrationBuilder.Sql("DELETE FROM catalog.title_age_rating;");

            migrationBuilder.DropForeignKey(
                name: "fk_title_age_rating_country",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.DropPrimaryKey(
                name: "pk_title_age_rating",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.DropIndex(
                name: "ix_title_age_rating_country_age",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.DropColumn(
                name: "country",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.DropColumn(
                name: "min_age",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.DropColumn(
                name: "raw_rating",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.AddColumn<int>(
                name: "age_rating_id",
                schema: "catalog",
                table: "title_age_rating",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "pk_title_age_rating",
                schema: "catalog",
                table: "title_age_rating",
                columns: new[] { "title_id", "age_rating_id" });

            migrationBuilder.CreateTable(
                name: "age_rating",
                schema: "catalog",
                columns: table => new
                {
                    age_rating_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    country = table.Column<string>(type: "char(2)", nullable: false),
                    rating = table.Column<string>(type: "text", nullable: false),
                    min_age = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_age_rating", x => x.age_rating_id);
                    table.ForeignKey(
                        name: "fk_age_rating_country",
                        column: x => x.country,
                        principalSchema: "catalog",
                        principalTable: "country",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_title_age_rating_rating_title",
                schema: "catalog",
                table: "title_age_rating",
                columns: new[] { "age_rating_id", "title_id" });

            migrationBuilder.CreateIndex(
                name: "ux_age_rating_country_rating",
                schema: "catalog",
                table: "age_rating",
                columns: new[] { "country", "rating" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_title_age_rating_age_rating",
                schema: "catalog",
                table: "title_age_rating",
                column: "age_rating_id",
                principalSchema: "catalog",
                principalTable: "age_rating",
                principalColumn: "age_rating_id",
                onDelete: ReferentialAction.Restrict);

            // Seed. Countries are normally filled by the import's reference-data step, so make sure the ones
            // used here exist; that step renames them later and never touches region.
            migrationBuilder.Sql("""
                INSERT INTO catalog.country (code, name) VALUES
                  ('US', 'United States of America'), ('GB', 'United Kingdom'), ('CA', 'Canada'),
                  ('DE', 'Germany'), ('FR', 'France'), ('AU', 'Australia'), ('NZ', 'New Zealand'),
                  ('BR', 'Brazil'), ('JP', 'Japan'), ('KR', 'South Korea'), ('IN', 'India')
                ON CONFLICT (code) DO NOTHING;
                """);

            // min_age is the youngest age the rating suggests or requires. "Parental guidance" ratings (PG) are 8.
            // Canada PG is 12 on purpose. NR and S (India, restricted audiences) have no age, so they are null.
            migrationBuilder.Sql("""
                INSERT INTO catalog.age_rating (country, rating, min_age) VALUES
                  ('US', 'G', 0), ('US', 'PG', 8), ('US', 'PG-13', 13), ('US', 'R', 17), ('US', 'NC-17', 18), ('US', 'NR', NULL),
                  ('US', 'TV-Y', 0), ('US', 'TV-G', 0), ('US', 'TV-Y7', 7), ('US', 'TV-Y7-FV', 7),
                  ('US', 'TV-PG', 8), ('US', 'TV-14', 14), ('US', 'TV-MA', 17),
                  ('GB', 'U', 0), ('GB', 'PG', 8), ('GB', '12', 12), ('GB', '12A', 12), ('GB', '15', 15), ('GB', '18', 18), ('GB', 'R18', 18),
                  ('CA', 'G', 0), ('CA', 'C', 0), ('CA', 'C8', 8), ('CA', 'PG', 12), ('CA', '14A', 14), ('CA', '14+', 14),
                  ('CA', '18A', 18), ('CA', '18+', 18), ('CA', 'R', 18), ('CA', 'A', 18),
                  ('DE', '0', 0), ('DE', '6', 6), ('DE', '12', 12), ('DE', '16', 16), ('DE', '18', 18),
                  ('FR', 'U', 0), ('FR', '10', 10), ('FR', '12', 12), ('FR', '16', 16), ('FR', '18', 18),
                  ('AU', 'P', 0), ('AU', 'C', 0), ('AU', 'G', 0), ('AU', 'PG', 8), ('AU', 'M', 15), ('AU', 'MA15+', 15),
                  ('AU', 'AV15+', 15), ('AU', 'R18+', 18), ('AU', 'X18+', 18),
                  ('NZ', 'G', 0), ('NZ', 'PG', 8), ('NZ', 'M', 16), ('NZ', 'R13', 13), ('NZ', 'R15', 15),
                  ('NZ', 'R16', 16), ('NZ', 'R18', 18), ('NZ', 'R', 18),
                  ('BR', 'L', 0), ('BR', '10', 10), ('BR', '12', 12), ('BR', '14', 14), ('BR', '16', 16), ('BR', '18', 18),
                  ('JP', 'G', 0), ('JP', 'PG12', 12), ('JP', 'R15+', 15), ('JP', 'R18+', 18),
                  ('KR', 'ALL', 0), ('KR', '7', 7), ('KR', '12', 12), ('KR', '15', 15), ('KR', '18', 18), ('KR', '19', 19),
                  ('IN', 'U', 0), ('IN', 'UA', 12), ('IN', 'UA 7+', 7), ('IN', 'UA 13+', 13), ('IN', 'UA 16+', 16),
                  ('IN', 'A', 18), ('IN', 'S', NULL)
                ON CONFLICT (country, rating) DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_title_age_rating_age_rating",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.DropTable(
                name: "age_rating",
                schema: "catalog");

            migrationBuilder.DropPrimaryKey(
                name: "pk_title_age_rating",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.DropIndex(
                name: "ix_title_age_rating_rating_title",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.DropColumn(
                name: "age_rating_id",
                schema: "catalog",
                table: "title_age_rating");

            migrationBuilder.AddColumn<string>(
                name: "country",
                schema: "catalog",
                table: "title_age_rating",
                type: "char(2)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<short>(
                name: "min_age",
                schema: "catalog",
                table: "title_age_rating",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "raw_rating",
                schema: "catalog",
                table: "title_age_rating",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "pk_title_age_rating",
                schema: "catalog",
                table: "title_age_rating",
                columns: new[] { "title_id", "country" });

            migrationBuilder.CreateIndex(
                name: "ix_title_age_rating_country_age",
                schema: "catalog",
                table: "title_age_rating",
                columns: new[] { "country", "min_age" });

            migrationBuilder.AddForeignKey(
                name: "fk_title_age_rating_country",
                schema: "catalog",
                table: "title_age_rating",
                column: "country",
                principalSchema: "catalog",
                principalTable: "country",
                principalColumn: "code",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
