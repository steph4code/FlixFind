using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class RefreshMoodTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Moods are the tags in the "emotional register" category. Brings them in line with
            // docs/flixfind_vocabularies.json: 22 become 13, in the order the home page shows them. Rows are matched
            // by slug, so ids and every title that carries a tag are kept. Four are renamed in place to plainer words
            // (a new slug, label and description); nine are retired, which hides them from the picker and the
            // classifier but keeps them on the titles that already have them.
            migrationBuilder.Sql("""
                UPDATE catalog.tag SET slug = 'funny', label = 'Funny',
                  description = 'Makes you laugh out loud, from goofy and over-the-top to sharp and witty.' WHERE slug = 'silly';
                UPDATE catalog.tag SET slug = 'romantic', label = 'Romantic',
                  description = 'Love and romance at the heart of the story, with moments built to give you butterflies.' WHERE slug = 'swoon_worthy';
                UPDATE catalog.tag SET slug = 'heartwarming', label = 'Heartwarming',
                  description = 'Sweet, charming and warm-hearted, with playful or magical touches.' WHERE slug = 'whimsical';
                UPDATE catalog.tag SET slug = 'sad', label = 'Sad',
                  description = 'Quietly or openly sad: moving, wistful, and made to bring you to tears.' WHERE slug = 'tearjerker';

                UPDATE catalog.tag SET is_active = false
                  WHERE slug IN ('cozy', 'lighthearted', 'popcorn_entertainment', 'angst', 'bleak', 'gritty', 'creepy', 'cringe_comedy', 'melancholic');

                UPDATE catalog.tag AS t SET sort_order = o.position * 10
                  FROM unnest(ARRAY['feel_good', 'funny', 'romantic', 'heartwarming', 'inspiring', 'nostalgic', 'sad',
                                    'thought_provoking', 'epic', 'tense', 'scary', 'disturbing', 'dark_humor'])
                       WITH ORDINALITY AS o(slug, position)
                  WHERE t.slug = o.slug;
                """);

            // Saved watchlist items remember "mood:<slug>" as where the save came from; follow the renames.
            migrationBuilder.Sql("""
                UPDATE account.watchlist_item SET source = 'mood:funny' WHERE source = 'mood:silly';
                UPDATE account.watchlist_item SET source = 'mood:romantic' WHERE source = 'mood:swoon_worthy';
                UPDATE account.watchlist_item SET source = 'mood:heartwarming' WHERE source = 'mood:whimsical';
                UPDATE account.watchlist_item SET source = 'mood:sad' WHERE source = 'mood:tearjerker';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data change only: the old words and the retired tags are not restored.
        }
    }
}
