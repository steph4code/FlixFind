using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStreamingServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "avail");

            migrationBuilder.CreateTable(
                name: "streaming_service",
                schema: "avail",
                columns: table => new
                {
                    service_id = table.Column<short>(type: "smallint", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    access_model = table.Column<string>(type: "text", nullable: false),
                    logo_path = table.Column<string>(type: "text", nullable: true),
                    tmdb_provider_ids = table.Column<int[]>(type: "integer[]", nullable: false),
                    country_codes = table.Column<string[]>(type: "text[]", nullable: false, defaultValueSql: "'{}'"),
                    sort_order = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_streaming_service", x => x.service_id);
                    table.CheckConstraint("ck_streaming_service_access_model", "access_model IN ('subscription','free_with_ads','free_or_subscription','library_card','rent_or_buy')");
                });

            migrationBuilder.CreateTable(
                name: "user_service",
                schema: "account",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    service_id = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_service", x => new { x.user_id, x.service_id });
                    table.ForeignKey(
                        name: "fk_user_service_service",
                        column: x => x.service_id,
                        principalSchema: "avail",
                        principalTable: "streaming_service",
                        principalColumn: "service_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_service_user",
                        column: x => x.user_id,
                        principalSchema: "account",
                        principalTable: "user",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "avail",
                table: "streaming_service",
                columns: new[] { "service_id", "access_model", "country_codes", "logo_path", "name", "slug", "sort_order", "tmdb_provider_ids" },
                values: new object[,]
                {
                    { (short)1, "subscription", new string[0], null, "Netflix", "netflix", (short)10, new[] { 8, 1796 } },
                    { (short)2, "subscription", new string[0], null, "Prime Video", "prime-video", (short)20, new[] { 9, 119 } },
                    { (short)3, "subscription", new string[0], null, "Disney+", "disney-plus", (short)30, new[] { 337 } },
                    { (short)4, "subscription", new string[0], null, "Max", "max", (short)40, new[] { 1899, 384 } },
                    { (short)5, "subscription", new string[0], null, "Hulu", "hulu", (short)50, new[] { 15 } },
                    { (short)6, "subscription", new string[0], null, "Apple TV+", "apple-tv-plus", (short)60, new[] { 350 } },
                    { (short)7, "free_with_ads", new string[0], null, "Peacock", "peacock", (short)70, new[] { 386, 387 } },
                    { (short)8, "subscription", new string[0], null, "Paramount+", "paramount-plus", (short)80, new[] { 531 } },
                    { (short)9, "subscription", new string[0], null, "Mubi", "mubi", (short)90, new[] { 11 } },
                    { (short)10, "free_or_subscription", new string[0], null, "Rakuten Viki", "rakuten-viki", (short)100, new[] { 344 } },
                    { (short)11, "subscription", new string[0], null, "Crunchyroll", "crunchyroll", (short)110, new[] { 283 } },
                    { (short)12, "library_card", new string[0], null, "Kanopy", "kanopy", (short)120, new[] { 191 } },
                    { (short)13, "free_with_ads", new string[0], null, "Tubi", "tubi", (short)130, new[] { 73 } },
                    { (short)14, "free_with_ads", new string[0], null, "Pluto TV", "pluto-tv", (short)140, new[] { 300 } },
                    { (short)15, "subscription", new string[0], null, "The Criterion Channel", "criterion-channel", (short)150, new[] { 258 } },
                    { (short)16, "rent_or_buy", new string[0], null, "Fandango at Home", "fandango-at-home", (short)160, new[] { 7 } },
                    { (short)17, "subscription", new string[0], null, "Sundance Now", "sundance-now", (short)170, new[] { 143 } }
                });

            migrationBuilder.CreateIndex(
                name: "uq_streaming_service_slug",
                schema: "avail",
                table: "streaming_service",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_service_service",
                schema: "account",
                table: "user_service",
                column: "service_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_service",
                schema: "account");

            migrationBuilder.DropTable(
                name: "streaming_service",
                schema: "avail");
        }
    }
}
