using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedContentWarningTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The "Leave out anything with" choices on the filters form. Ids 21-28; moods use 1-8.
            migrationBuilder.Sql("""
                INSERT INTO catalog.tag (tag_id, slug, tag_type, label, description, sort_order) VALUES
                  (21, 'sexual-violence',   'content_warning', 'Sexual violence',   'Rape or sexual assault is depicted or a major plot element.', 10),
                  (22, 'child-abuse',       'content_warning', 'Child abuse',       'A child is abused or seriously harmed, on screen or as a central plot element.', 20),
                  (23, 'graphic-violence',  'content_warning', 'Graphic violence',  'Violence shown in explicit, bloody detail.', 30),
                  (24, 'animal-harm',       'content_warning', 'Animal harm',       'An animal is hurt or killed on screen.', 40),
                  (25, 'self-harm-suicide', 'content_warning', 'Self-harm or suicide', 'Self-harm or suicide is depicted or a major plot element.', 50),
                  (26, 'drug-use',          'content_warning', 'Drug use',          'Illegal drug use or addiction is shown prominently.', 60),
                  (27, 'jump-scares',       'content_warning', 'Jump scares',       'Relies on sudden loud or startling moments.', 70),
                  (28, 'strong-language',   'content_warning', 'Strong language',   'Frequent or harsh swearing.', 80)
                ON CONFLICT (tag_id) DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM catalog.tag WHERE tag_id BETWEEN 21 AND 28;");
        }
    }
}
