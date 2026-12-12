using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tag",
                schema: "catalog",
                columns: table => new
                {
                    tag_id = table.Column<short>(type: "smallint", nullable: false),
                    slug = table.Column<string>(type: "text", nullable: false),
                    tag_type = table.Column<string>(type: "text", nullable: false),
                    label = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tag", x => x.tag_id);
                    table.CheckConstraint("ck_tag_type", "tag_type IN ('mood','theme','setting','era','pace','content_warning','format','reception')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_tag_type_sort",
                schema: "catalog",
                table: "tag",
                columns: new[] { "tag_type", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "uq_tag_slug",
                schema: "catalog",
                table: "tag",
                column: "slug",
                unique: true);

            // Starter moods. Plain SQL rather than HasData so later content edits are never fought by migrations.
            migrationBuilder.Sql("""
                INSERT INTO catalog.tag (tag_id, slug, tag_type, label, description, sort_order) VALUES
                  (1, 'cozy',         'mood', 'Cozy',         'Warm, comforting and low-stakes; easy to settle into.', 10),
                  (2, 'dark',         'mood', 'Dark',         'Grim or morally murky tone, heavy subject matter.', 20),
                  (3, 'funny',        'mood', 'Funny',        'Comedy is the main draw; meant to make you laugh.', 30),
                  (4, 'tense',        'mood', 'Tense',        'Suspenseful and gripping; keeps you on edge.', 40),
                  (5, 'romantic',     'mood', 'Romantic',     'Love or a love story is central.', 50),
                  (6, 'mind-bending', 'mood', 'Mind-bending', 'Twisty, puzzling or reality-warping; rewards close attention.', 60),
                  (7, 'feel-good',    'mood', 'Feel-good',    'Leaves you uplifted, hopeful or smiling.', 70),
                  (8, 'epic',         'mood', 'Epic',         'Grand scale, sweeping stakes or world-building.', 80)
                ON CONFLICT (tag_id) DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tag",
                schema: "catalog");
        }
    }
}
