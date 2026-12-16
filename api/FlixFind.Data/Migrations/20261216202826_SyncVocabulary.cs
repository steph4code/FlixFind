using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlixFind.Data.Migrations
{
    /// <inheritdoc />
    public partial class SyncVocabulary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "does_not_count",
                schema: "catalog",
                table: "content_warning",
                type: "text",
                nullable: true);

            // Brings the vocabulary in line with docs/flixfind_vocabularies.json. Rows are matched by slug, so ids
            // and every reference to them are kept. Time period and ending descriptions leave out the shared rule
            // sentence, as in the first seed; the prompt states it once.

            // Content warnings: 36 become 8. Two are renamed in place so their ids and saved choices carry over.
            migrationBuilder.Sql("""
                UPDATE catalog.content_warning SET slug = 'graphic_violence_or_gore' WHERE content_warning_id = 3;
                UPDATE catalog.content_warning SET slug = 'vomit' WHERE content_warning_id = 36;
                """);

            migrationBuilder.Sql("""
                INSERT INTO catalog.content_warning (content_warning_id, slug, label, description, does_not_count, sort_order) VALUES
                  (1, 'sexual_violence', 'Sexual violence', 'Rape, sexual assault, sexual coercion or sexual slavery, shown or clearly described as having happened to a character.', 'Jokes, accusations or threats that are never carried out; consensual sex scenes.', 10),
                  (36, 'vomit', 'Vomit', 'A person or creature visibly vomits on screen.', 'Vomiting that is only heard or implied; gagging; superpowers or substances that merely resemble vomit.', 20),
                  (4, 'animal_harm', 'Animal harm', 'A real or realistic animal is shown being hurt, killed or dying, including the death of a pet.', 'Talking or humanlike animal characters; humans transformed into animals; monsters, dragons and fantasy creatures; animals already dead or served as food; slapstick, or an animal used as a prop or weapon, where it is not shown hurt.', 30),
                  (5, 'self_harm_or_suicide', 'Self-harm or suicide', 'A character deliberately injures themselves as self-harm, attempts or dies by suicide, or seriously considers or discusses suicide.', 'Heroic self-sacrifice to save others; suicide attacks in battle; reckless stunts or threats made as a joke or romantic gesture; self-injury done for another purpose, such as signalling.', 40),
                  (3, 'graphic_violence_or_gore', 'Graphic violence or gore', 'Violence with visible blood, wounds or injury detail, or bodies or remains shown in detail.', 'Bloodless action; violence that happens off screen; cartoon slapstick; brief, stylised blood with no wound detail.', 50),
                  (2, 'child_abuse', 'Child abuse', 'A child (under 18) is physically, sexually or emotionally abused, exploited or seriously neglected by a parent, caregiver or adult with power over them, shown or clearly described, including recalled memories.', 'Strict or controlling parenting; a single angry act such as breaking a child''s possession; a child in danger from a villain who is not abusing them; abuse of adults.', 60),
                  (37, 'slurs_and_hate_speech', 'Slurs and hate speech', 'A slur targeting race, ethnicity, religion, sexuality, gender identity or disability is spoken or written, or a character is harassed for one of these traits.', 'General insults such as ''trash'', ''idiot'' or ''stupid''; class contempt; rudeness not tied to identity.', 70),
                  (15, 'flashing_lights', 'Flashing lights', 'Sustained strobing, rapid flashing or rapidly alternating bright images that could affect photosensitive viewers.', 'A single camera flash; a slowly flickering light; ordinary lightning.', 80)
                ON CONFLICT (slug) DO UPDATE SET label = EXCLUDED.label, description = EXCLUDED.description, does_not_count = EXCLUDED.does_not_count, sort_order = EXCLUDED.sort_order, is_active = true;
                """);

            // Saved choices on a dropped warning move to the warning that now covers it: gore to graphic violence
            // or gore, racist abuse and homophobia or transphobia to slurs and hate speech. Then the 28 dropped
            // warnings go, children first because both foreign keys restrict. This is the one time warnings are
            // deleted rather than retired.
            migrationBuilder.Sql("""
                INSERT INTO account.user_default_exclusion (user_id, content_warning_id)
                  SELECT user_id, 3 FROM account.user_default_exclusion WHERE content_warning_id = 9
                ON CONFLICT DO NOTHING;
                INSERT INTO account.user_default_exclusion (user_id, content_warning_id)
                  SELECT user_id, 37 FROM account.user_default_exclusion WHERE content_warning_id IN (27, 28)
                ON CONFLICT DO NOTHING;

                DELETE FROM account.user_default_exclusion WHERE content_warning_id NOT IN (1, 2, 3, 4, 5, 15, 36, 37);
                DELETE FROM catalog.title_content_warning WHERE content_warning_id NOT IN (1, 2, 3, 4, 5, 15, 36, 37);
                DELETE FROM catalog.content_warning WHERE content_warning_id NOT IN (1, 2, 3, 4, 5, 15, 36, 37);
                """);

            // Genres, the single-choice lookups and tag categories, upserted by slug.
            migrationBuilder.Sql("""
                INSERT INTO catalog.format (format_id, slug, label, description, sort_order) VALUES
                  (1, 'live_action', 'Live action', 'Scripted fiction performed by real actors, including puppetry and effects-heavy productions. Use this when no other format applies.', 10),
                  (2, 'animation', 'Animation', 'Animated fiction made with 2D or CGI techniques that is not anime and not stop-motion, such as western cartoons, CGI features and Chinese donghua.', 20),
                  (3, 'anime', 'Anime', 'Animation produced in Japan, or by Japanese anime studios, in the anime tradition.', 30),
                  (4, 'stop_motion', 'Stop-motion', 'Animation made by photographing physical models, clay or puppets frame by frame. Takes precedence over animation and anime.', 40),
                  (5, 'mixed_live_action_animation', 'Live action and animation', 'Real actors and animated characters share the screen as a core feature of the production. Takes precedence over live action and animation.', 50),
                  (6, 'documentary', 'Documentary', 'Non-fiction film or series about real people, events or subjects, including docuseries and animated documentaries. Dramatised biopics with actors are live action, not documentary. Takes precedence over every other format.', 60),
                  (7, 'reality', 'Reality', 'Unscripted TV built around real people in constructed situations: competitions, game shows, dating shows, makeovers and docusoaps.', 70),
                  (8, 'stand_up_special', 'Stand-up special', 'A recorded stand-up comedy performance by one or more comedians.', 80),
                  (9, 'live_performance', 'Live performance recording', 'A recording of a concert, stage play, stage musical, opera, ballet or other live performance.', 90),
                  (10, 'talk_and_variety', 'Talk and variety', 'Talk shows, late-night shows, variety shows, panel shows and news or current-affairs programmes.', 100)
                ON CONFLICT (slug) DO UPDATE SET label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.audience (audience_id, slug, label, description, sort_order) VALUES
                  (1, 'preschool', 'Preschool', 'Made primarily for children aged about 2 to 6.', 10),
                  (2, 'kids', 'Kids', 'Made primarily for children aged about 6 to 12; adults are not the main target.', 20),
                  (3, 'family', 'Family', 'Made to be enjoyed together by children and adults, with something for both.', 30),
                  (4, 'teen', 'Teen', 'Made primarily for teenagers aged about 13 to 17.', 40),
                  (5, 'adult', 'Adult', 'Made for adults; may contain mature themes or content.', 50)
                ON CONFLICT (slug) DO UPDATE SET label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.based_on (based_on_id, slug, label, description, sort_order) VALUES
                  (1, 'original', 'Original', 'An original story not adapted from earlier material. Also used for non-fiction formats (documentary, reality, stand-up, talk) that are not adaptations, and for sequels or spin-offs of original franchises.', 10),
                  (2, 'true_story', 'True story', 'A scripted, dramatised account of real events or real people, including adaptations of memoirs, biographies and journalism. Takes precedence over book.', 20),
                  (3, 'book', 'Book', 'Adapted from fictional prose: novels, novellas, short stories, light novels or web novels.', 30),
                  (4, 'comic', 'Comic', 'Adapted from comics, manga, manhwa, manhua, webtoons or graphic novels.', 40),
                  (5, 'game', 'Game', 'Adapted from a video game, board game, or tabletop or card game.', 50),
                  (6, 'play_or_musical', 'Play or musical', 'Adapted from a stage play, stage musical or opera.', 60),
                  (7, 'folklore_or_myth', 'Folklore or myth', 'Retells traditional material: myths, legends, fairy tales, folk tales, epics or religious texts. Takes precedence over book.', 70),
                  (8, 'remake', 'Remake', 'A new version of an earlier film or series, including reboots and remakes in another country or language. A fresh adaptation of a book counts as book. Sequels, prequels and spin-offs are not remakes: they take the source of their franchise.', 80),
                  (9, 'other', 'Other source', 'Any other source: songs, podcasts, toys, short films expanded into features, or other material.', 90)
                ON CONFLICT (slug) DO UPDATE SET label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.protagonist_age (protagonist_age_id, slug, label, description, sort_order) VALUES
                  (1, 'child', 'Child', 'The main character or characters are children aged 12 or under (or the equivalent life stage for non-human characters).', 10),
                  (2, 'teen', 'Teen', 'The main characters are teenagers aged about 13 to 18, or in secondary school.', 20),
                  (3, 'young_adult', 'Young adult', 'The main characters are out of secondary school and aged about 18 to 29.', 30),
                  (4, 'adult', 'Adult', 'The main characters are aged about 30 to 59.', 40),
                  (5, 'older_adult', 'Older adult', 'The main characters are aged 60 or older.', 50),
                  (6, 'mixed', 'Mixed ages', 'The main characters span two or more of these age groups, with no single dominant group.', 60),
                  (7, 'not_applicable', 'No protagonist', 'No central characters: topic, nature or science documentaries, compilations, talk shows.', 70)
                ON CONFLICT (slug) DO UPDATE SET label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.ending (ending_id, slug, label, description, sort_order) VALUES
                  (1, 'happy', 'Happy', 'The main conflict is resolved and the main characters end clearly better off; earlier losses are not the note the story ends on.', 10),
                  (2, 'bittersweet', 'Bittersweet', 'The main goal is achieved or the conflict resolved, but at a significant cost the story asks you to mourn, such as a death, a separation or a sacrifice.', 20),
                  (3, 'sad', 'Sad', 'Ends in defeat, death, separation or tragedy for the main characters, with no triumph that outweighs it.', 30),
                  (4, 'ambiguous', 'Ambiguous', 'The story is complete, but what really happened or what the ending means is deliberately left to interpretation.', 40),
                  (5, 'open', 'Open', 'Main plot threads are left unresolved: a cliffhanger, or a deliberate stop before resolution. What happened is clear; what comes next is not. A series that was cancelled or is still running counts only if its latest finale leaves the main characters'' story unresolved.', 50),
                  (6, 'not_applicable', 'No story ending', 'Non-narrative titles with no story to end: topic documentaries, stand-up, talk shows, performance recordings.', 60)
                ON CONFLICT (slug) DO UPDATE SET label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.time_period (time_period_id, slug, label, description, sort_order) VALUES
                  (1, 'prehistoric', 'Prehistoric', 'Before written history: the Stone Age, cave dwellers, or the age of dinosaurs.', 10),
                  (2, 'ancient', 'Ancient', 'From the first civilisations up to about 500 CE: ancient Egypt, Greece, Rome, China, India and similar.', 20),
                  (3, 'medieval', 'Medieval', 'About 500 to 1499: the Middle Ages and its equivalents worldwide, such as Goryeo, Heian Japan and Tang or Song China.', 30),
                  (4, 'early_modern', '1500s–1700s', 'About 1500 to 1799: Renaissance, Tudor and Elizabethan England, Mughal India, Joseon Korea, Edo Japan, early Qing China, the age of sail.', 40),
                  (5, '1800s', '1800s', '1800 to 1899: Regency, Victorian, Meiji and the American frontier.', 50),
                  (6, '1900s', '1900–1909', '1900 to 1909, the Edwardian era.', 60),
                  (7, '1910s', '1910s', '1910 to 1919, including the First World War.', 70),
                  (8, '1920s', '1920s', '1920 to 1929.', 80),
                  (9, '1930s', '1930s', '1930 to 1939, including the Great Depression.', 90),
                  (10, '1940s', '1940s', '1940 to 1949, including the Second World War.', 100),
                  (11, '1950s', '1950s', '1950 to 1959.', 110),
                  (12, '1960s', '1960s', '1960 to 1969.', 120),
                  (13, '1970s', '1970s', '1970 to 1979.', 130),
                  (14, '1980s', '1980s', '1980 to 1989.', 140),
                  (15, '1990s', '1990s', '1990 to 1999.', 150),
                  (16, '2000s', '2000s', '2000 to 2009.', 160),
                  (17, '2010s', '2010s', '2010 to 2019.', 170),
                  (18, 'present_day', 'Present day', '2020 or later, in a world like ours today.', 180),
                  (19, 'near_future', 'Near future', 'A recognisable future within roughly a century from now.', 190),
                  (20, 'far_future', 'Far future', 'A distant future far removed from today''s world.', 200),
                  (21, 'timeless_or_secondary_world', 'Timeless or invented world', 'An invented fantasy world with no link to real history, or a setting with no identifiable era.', 210)
                ON CONFLICT (slug) DO UPDATE SET label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.genre (genre_id, slug, label, description, sort_order) VALUES
                  (1, 'action', 'Action', 'Driven by physical conflict: fights, chases, shootouts, stunts and explosions.', 10),
                  (2, 'adventure', 'Adventure', 'Characters set out on an exciting journey or expedition into the unknown.', 20),
                  (3, 'biography', 'Biography', 'Centred on the life, or a defining period, of a real person.', 30),
                  (4, 'comedy', 'Comedy', 'Made primarily to make the audience laugh.', 40),
                  (5, 'crime', 'Crime', 'Centred on criminals, crimes or those who investigate and fight them.', 50),
                  (6, 'drama', 'Drama', 'Serious, character-driven storytelling built on emotional and interpersonal conflict.', 60),
                  (7, 'fantasy', 'Fantasy', 'Features magic, supernatural forces or invented worlds that cannot exist in reality.', 70),
                  (8, 'history', 'History', 'Dramatises or explores real historical periods and events as its central focus.', 80),
                  (9, 'horror', 'Horror', 'Made primarily to frighten, disturb or create dread.', 90),
                  (10, 'martial_arts', 'Martial arts', 'Hand-to-hand fighting skill is central, including kung fu, wuxia, karate and similar traditions.', 100),
                  (11, 'music', 'Music', 'About musicians, bands or making music, where songs are performed as part of the world rather than as musical numbers.', 110),
                  (12, 'musical', 'Musical', 'Characters express the story through song, and often dance, as a core storytelling device.', 120),
                  (13, 'mystery', 'Mystery', 'Driven by a puzzle, crime or secret that the characters and audience try to solve.', 130),
                  (14, 'romance', 'Romance', 'A romantic relationship is a central storyline.', 140),
                  (15, 'sci_fi', 'Sci-fi', 'Built on speculative science or technology: space, futures, aliens, time travel, advanced tech.', 150),
                  (16, 'sports', 'Sports', 'A sport, athletes or a competition in a sport is central to the story.', 160),
                  (17, 'superhero', 'Superhero', 'Costumed or super-powered heroes and villains in the superhero tradition.', 170),
                  (18, 'thriller', 'Thriller', 'Built to create suspense and excitement through danger, threat and high stakes.', 180),
                  (19, 'war', 'War', 'Warfare, soldiers or life during war is central.', 190),
                  (20, 'western', 'Western', 'Set in the American frontier or its equivalents, with cowboys, outlaws and lawmen.', 200)
                ON CONFLICT (slug) DO UPDATE SET label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.tag_category (tag_category_id, slug, label, description, sort_order) VALUES
                  (1, 'story_elements_and_tropes', 'Story elements and tropes', 'Story elements and tropes', 10),
                  (2, 'character_types', 'Character types', 'Character types', 20),
                  (3, 'settings', 'Settings', 'Settings', 30),
                  (4, 'themes', 'Themes', 'Themes', 40),
                  (5, 'emotional_register', 'Emotional register', 'Emotional register', 50),
                  (6, 'structure_and_style', 'Structure and style', 'Structure and style', 60),
                  (7, 'viewing_context', 'Viewing context', 'Viewing context', 70),
                  (8, 'spoilers', 'Spoilers', 'Spoilers', 80)
                ON CONFLICT (slug) DO UPDATE SET label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;
                """);

            // Tags, upserted by slug; new tags get ids 272-276. A tag no longer in the file is retired, not deleted.
            migrationBuilder.Sql("""
                INSERT INTO catalog.tag (tag_id, tag_category_id, slug, label, description, sort_order) VALUES
                  (1, 1, 'love_triangle', 'Love triangle', 'Three characters are romantically entangled, with one torn between two others.', 10),
                  (2, 1, 'enemies_to_lovers', 'Enemies to lovers', 'Two characters who start as rivals or enemies fall in love over the course of the story.', 20),
                  (3, 1, 'friends_to_lovers', 'Friends to lovers', 'Close friends gradually become a couple.', 30),
                  (4, 1, 'second_chance_romance', 'Second chance romance', 'A former couple reconnect and try again.', 40),
                  (5, 1, 'fake_relationship', 'Fake relationship', 'Two people fake a relationship or enter a marriage of convenience, and real feelings develop.', 50),
                  (6, 1, 'arranged_marriage', 'Arranged marriage', 'A marriage between the main characters is formally arranged by their families. Parents merely pushing a child to marry well does not count.', 60),
                  (7, 1, 'forbidden_love', 'Forbidden love', 'A romance opposed by family, society, religion or rules.', 70),
                  (8, 1, 'cinderella_romance', 'Cinderella romance', 'A romance between someone ordinary or poor and someone rich or powerful.', 80),
                  (9, 1, 'age_gap_romance', 'Age-gap romance', 'A romance with a significant age difference between the partners.', 90),
                  (10, 1, 'workplace_romance', 'Workplace romance', 'Coworkers, or a boss and employee, fall in love.', 100),
                  (11, 1, 'holiday_romance', 'Holiday or summer romance', 'A romance that starts on a trip, a vacation or during one summer.', 110),
                  (12, 1, 'first_love', 'First love', 'A character experiences their first love.', 120),
                  (13, 1, 'unrequited_love', 'Unrequited love', 'One character loves someone who does not love them back.', 130),
                  (14, 1, 'modern_dating', 'Modern dating', 'The ups and downs of dating today, including dating apps and singles life.', 140),
                  (15, 1, 'wedding', 'Wedding', 'A wedding, or the run-up to one, is central to the story.', 150),
                  (272, 1, 'meet_the_parents', 'Meet the parents', 'A character meets their partner''s family for the first time, and the visit drives the story.', 160),
                  (16, 1, 'marriage_in_crisis', 'Marriage in crisis', 'A married couple struggles, separates or divorces.', 170),
                  (17, 1, 'unexpected_pregnancy', 'Unexpected pregnancy', 'An unplanned pregnancy drives the story.', 180),
                  (18, 1, 'secret_identity', 'Secret identity', 'A character hides who they really are from others.', 190),
                  (19, 1, 'undercover', 'Undercover', 'A character infiltrates a group while pretending to be someone else.', 200),
                  (20, 1, 'mistaken_identity', 'Mistaken identity', 'A character is mistaken for someone else, driving the plot.', 210),
                  (21, 1, 'body_swap', 'Body swap', 'Characters wake up in each other''s bodies.', 220),
                  (22, 1, 'twins', 'Twins', 'Twins or look-alikes are central, including double roles.', 230),
                  (23, 1, 'long_lost_relative', 'Long-lost relative', 'A hidden or lost family member is revealed or reunited.', 240),
                  (24, 1, 'family_secrets', 'Family secrets', 'Hidden truths in a family drive the story.', 250),
                  (25, 1, 'inheritance_battle', 'Inheritance battle', 'Relatives or rivals fight over a fortune, company or succession.', 260),
                  (26, 1, 'memory_loss', 'Memory loss', 'A character loses, erases or recovers memories.', 270),
                  (27, 1, 'time_travel', 'Time travel', 'Characters travel to the past or future.', 280),
                  (28, 1, 'time_loop', 'Time loop', 'A character relives the same stretch of time again and again.', 290),
                  (29, 1, 'parallel_worlds', 'Parallel worlds', 'Characters encounter alternate versions of reality.', 300),
                  (30, 1, 'transported_to_another_world', 'Transported to another world', 'A character is pulled from our world into a fantasy or game world.', 310),
                  (31, 1, 'reincarnation', 'Reincarnation', 'A character is reborn or remembers past lives.', 320),
                  (32, 1, 'alternate_history', 'Alternate history', 'History plays out differently from how it really happened.', 330),
                  (33, 1, 'heists_and_cons', 'Heists and cons', 'A crew or schemer plans an elaborate theft, scam or con.', 340),
                  (34, 1, 'one_last_job', 'One last job', 'A retired professional is pulled back for a final mission.', 350),
                  (35, 1, 'revenge', 'Revenge', 'A character seeks vengeance for a wrong.', 360),
                  (36, 1, 'quest', 'Quest', 'Characters journey to find or achieve something, including treasure hunts and searches for lost artifacts.', 370),
                  (37, 1, 'survival', 'Survival', 'Characters struggle to stay alive against nature or circumstance.', 380),
                  (38, 1, 'escape', 'Escape', 'Characters try to break out of captivity or a trap.', 390),
                  (39, 1, 'on_the_run', 'On the run', 'A character flees from pursuers or the law.', 400),
                  (273, 1, 'chase', 'Chase', 'Extended pursuits, such as car, foot or vehicle chases, are a major part of the story.', 410),
                  (40, 1, 'framed_for_a_crime', 'Framed for a crime', 'A character is wrongly accused and must clear their name.', 420),
                  (41, 1, 'whodunit', 'Whodunit', 'Characters work out which of several suspects committed a crime.', 430),
                  (42, 1, 'serial_killer', 'Serial killer', 'A serial killer is hunted, or is a central character.', 440),
                  (43, 1, 'cold_case', 'Cold case', 'An old unsolved case is reopened.', 450),
                  (44, 1, 'courtroom_trial', 'Courtroom trial', 'A trial or legal battle is central.', 460),
                  (45, 1, 'conspiracy', 'Conspiracy', 'Characters uncover a hidden plot or a shadowy organization pulling the strings.', 470),
                  (46, 1, 'power_struggle', 'Power struggle', 'Factions scheme and fight for control of a throne, family, company or state.', 480),
                  (47, 1, 'espionage', 'Espionage', 'Spies, secret agents and intelligence operations.', 490),
                  (48, 1, 'organized_crime_and_drugs', 'Organized crime and drugs', 'Mafia families, gangs, cartels or the drug trade are central.', 500),
                  (49, 1, 'vigilante_justice', 'Vigilante justice', 'A character takes the law into their own hands.', 510),
                  (50, 1, 'rebellion_and_oppression', 'Rebellion and oppression', 'People live under tyranny or a ruling power and fight back against it.', 520),
                  (51, 1, 'alien_invasion', 'Alien invasion', 'Aliens attack or invade Earth. Aliens living secretly or peacefully among humans do not count.', 530),
                  (52, 1, 'first_contact', 'First contact', 'Humans meet alien life for the first time.', 540),
                  (53, 1, 'zombies', 'Zombies', 'The dead rise and spread.', 550),
                  (54, 1, 'pandemic', 'Pandemic', 'A deadly disease outbreak threatens society.', 560),
                  (55, 1, 'natural_disaster', 'Natural disaster', 'An earthquake, flood, storm, volcano or other disaster drives the story.', 570),
                  (56, 1, 'giant_monsters', 'Giant monsters', 'Huge creatures threaten cities or the world.', 580),
                  (57, 1, 'animal_attack', 'Animal attack', 'Dangerous animals hunt or attack people.', 590),
                  (58, 1, 'dinosaurs', 'Dinosaurs', 'Dinosaurs appear as a central element.', 600),
                  (59, 1, 'ghosts', 'Ghosts', 'Ghosts, spirits or hauntings.', 610),
                  (60, 1, 'demonic_possession', 'Demonic possession', 'A person is possessed by a demon or evil spirit.', 620),
                  (61, 1, 'vampires', 'Vampires', 'Vampires are central characters or threats.', 630),
                  (62, 1, 'werewolves', 'Werewolves', 'Werewolves or human-animal shapeshifters.', 640),
                  (63, 1, 'magic', 'Magic', 'Characters use magic, spells or witchcraft.', 650),
                  (64, 1, 'mythical_creatures', 'Mythical creatures', 'Dragons, fairies, gumiho, yokai and other creatures of legend.', 660),
                  (65, 1, 'gods_and_deities', 'Gods and deities', 'Gods, demigods or divine beings are characters.', 670),
                  (66, 1, 'afterlife', 'Afterlife', 'Stories set in or about life after death.', 680),
                  (67, 1, 'curse', 'Curse', 'A character or place is under a curse.', 690),
                  (68, 1, 'cult', 'Cult', 'A cult or sect is central to the story.', 700),
                  (69, 1, 'slasher', 'Slasher', 'A masked or relentless killer stalks and kills a group of victims.', 710),
                  (70, 1, 'home_invasion', 'Home invasion', 'Intruders break into a home and terrorise its occupants.', 720),
                  (71, 1, 'folk_horror', 'Folk horror', 'Horror rooted in rural communities, rituals and old beliefs.', 730),
                  (72, 1, 'chosen_one', 'Chosen one', 'A character is destined or prophesied to save the world.', 740),
                  (73, 1, 'cultivation', 'Cultivation', 'Characters train to gain spiritual power or immortality, as in xianxia dramas.', 750),
                  (74, 1, 'superpowers', 'Superpowers', 'Characters have extraordinary abilities, outside or inside the superhero tradition.', 760),
                  (75, 1, 'mecha', 'Mecha', 'Giant piloted robots.', 770),
                  (76, 1, 'magical_girl', 'Magical girl', 'Girls transform to fight evil with magical powers.', 780),
                  (77, 1, 'ai_and_robots', 'AI and robots', 'Artificial intelligence, robots or androids are central.', 790),
                  (78, 1, 'virtual_worlds', 'Virtual worlds', 'Characters live in or enter a simulation, game world or virtual reality.', 800),
                  (79, 1, 'experiment_gone_wrong', 'Experiment gone wrong', 'A scientific experiment creates danger.', 810),
                  (274, 1, 'hypnosis_or_mind_control', 'Hypnosis or mind control', 'Characters are hypnotised, brainwashed or have their minds controlled by someone else.', 820),
                  (80, 1, 'competition', 'Competition', 'A contest or tournament structures the story.', 830),
                  (81, 1, 'underdog', 'Underdog', 'An unlikely, less-skilled or less-favoured competitor or team fights against the odds. Elite or record-setting athletes do not count.', 840),
                  (82, 1, 'rags_to_riches', 'Rags to riches', 'A character rises from poverty to wealth or success.', 850),
                  (83, 1, 'rise_to_fame', 'Rise to fame', 'A character pursues or achieves fame and celebrity.', 860),
                  (84, 1, 'fish_out_of_water', 'Fish out of water', 'A character is thrown into an unfamiliar world.', 870),
                  (85, 1, 'found_family', 'Found family', 'Unrelated people form a family-like bond.', 880),
                  (86, 1, 'mismatched_partners', 'Mismatched partners', 'Two very different people must work together.', 890),
                  (87, 1, 'team_on_a_mission', 'Team on a mission', 'A team is assembled for a dangerous mission.', 900),
                  (88, 1, 'bucket_list', 'Bucket list', 'A character sets out to do things before they die or before time runs out.', 910),
                  (89, 1, 'investigative_journalism', 'Investigative journalism', 'Reporters dig into a story.', 920),
                  (90, 1, 'food_and_cooking', 'Food and cooking', 'Cooking, chefs, restaurants or food culture are central.', 930),
                  (91, 1, 'dance', 'Dance', 'Dancing, dancers or a dance competition is central.', 940),
                  (92, 1, 'artists', 'Artists', 'Painters, writers or other artists and their creative work.', 950),
                  (93, 1, 'show_business', 'Show business', 'The film, TV or theater industry behind the scenes.', 960),
                  (94, 1, 'idols_and_pop_stars', 'Idols and pop stars', 'Pop idols, K-pop or J-pop groups and the idol industry.', 970),
                  (95, 1, 'fashion_world', 'Fashion world', 'The fashion industry, designers and models.', 980),
                  (96, 1, 'business_and_finance', 'Business and finance', 'Companies, founders, banks, stock markets and corporate battles.', 990),
                  (97, 1, 'gambling', 'Gambling', 'Casinos, poker or high-stakes betting.', 1000),
                  (98, 1, 'street_racing', 'Street racing', 'Fast cars, illegal races and car culture.', 1010),
                  (99, 1, 'makeovers_and_renovation', 'Makeovers and renovation', 'Transforming a person, home or business.', 1020),
                  (100, 1, 'animal_companion', 'Animal companion', 'A bond between a person and an animal, such as a dog or horse, is central.', 1030),
                  (101, 1, 'samurai_and_ninjas', 'Samurai and ninjas', 'Samurai, ronin or ninja are central characters.', 1040),
                  (102, 1, 'pirates', 'Pirates', 'Pirates and life at sea outside the law.', 1050),
                  (103, 1, 'missing_person', 'Missing person', 'The search for someone who has vanished drives the story.', 1060),
                  (104, 1, 'deadly_game', 'Deadly game', 'Characters are forced into a game or contest where losers die.', 1070),
                  (105, 1, 'monster_hunters', 'Monster hunters', 'Characters hunt demons, monsters or supernatural threats.', 1080),
                  (106, 1, 'hackers', 'Hackers', 'Hacking or cybercrime is central.', 1090),
                  (107, 1, 'school_club', 'School club', 'Members of a school club or team pursue a shared activity.', 1100),
                  (108, 1, 'betrayal', 'Betrayal', 'A trusted ally turns against a character.', 1110),
                  (109, 2, 'strong_female_lead', 'Strong female lead', 'A capable, determined woman drives the story.', 10),
                  (110, 2, 'antihero', 'Antihero', 'The protagonist is morally grey or lacks conventional heroic qualities, but we still root for them.', 20),
                  (111, 2, 'villain_protagonist', 'Villain protagonist', 'The main character is the bad guy.', 30),
                  (112, 2, 'sympathetic_villain', 'Sympathetic villain', 'The antagonist has understandable motives or a tragic backstory.', 40),
                  (113, 2, 'ensemble_cast', 'Ensemble cast', 'A large group of characters share the spotlight.', 50),
                  (114, 2, 'reluctant_hero', 'Reluctant hero', 'An ordinary person is pulled into extraordinary events and has to rise to them.', 60),
                  (115, 2, 'one_man_army', 'One-man army', 'A lone, highly skilled fighter takes on overwhelming numbers.', 70),
                  (116, 2, 'genius', 'Genius', 'A character with exceptional intellect or talent.', 80),
                  (117, 2, 'detectives_and_police', 'Detectives and police', 'Detectives, police officers or private investigators lead the story.', 90),
                  (118, 2, 'assassin', 'Assassin', 'A professional killer is a central character.', 100),
                  (119, 2, 'military_veteran', 'Military veteran', 'A former soldier adjusting to life after service.', 110),
                  (120, 2, 'teacher', 'Teacher', 'A teacher and their students are central.', 120),
                  (121, 2, 'mentor_and_protege', 'Mentor and protégé', 'An experienced guide trains a student.', 130),
                  (122, 2, 'rich_heir', 'Rich heir', 'A wealthy heir or heiress, such as a chaebol heir.', 140),
                  (123, 2, 'bad_boy', 'Bad boy', 'A rebellious, dangerous love interest.', 150),
                  (124, 2, 'grumpy_and_sunshine', 'Grumpy and sunshine', 'A grumpy, cold or aloof character is paired with a warm, cheerful one and slowly thaws.', 160),
                  (125, 2, 'mean_girls', 'Mean girls', 'A clique of popular, cruel girls.', 170),
                  (126, 2, 'misfits_and_outcasts', 'Misfits and outcasts', 'Outsiders who do not fit in.', 180),
                  (127, 2, 'single_parent', 'Single parent', 'A single mother or father raising children.', 190),
                  (128, 2, 'parent_and_child', 'Parent and child', 'The relationship between parents and children, including the joys and struggles of raising kids.', 200),
                  (129, 2, 'siblings', 'Siblings', 'The bond or rivalry between siblings is central.', 210),
                  (130, 2, 'orphan', 'Orphan', 'A main character is an orphan.', 220),
                  (131, 2, 'talking_animals', 'Talking animals', 'Animals who talk and act as characters.', 230),
                  (132, 2, 'femme_fatale', 'Femme fatale', 'A seductive, dangerous woman who leads others into trouble.', 240),
                  (133, 2, 'lovable_rogue', 'Lovable rogue', 'A charming scoundrel with a good heart underneath.', 250),
                  (134, 2, 'criminal_protagonist', 'Criminal protagonist', 'The protagonist is a criminal.', 260),
                  (135, 3, 'high_school', 'High school', 'Set mainly in or around a high school or secondary school.', 10),
                  (136, 3, 'primary_school', 'Primary school', 'Set in an elementary, primary or middle school.', 20),
                  (137, 3, 'university', 'University', 'Set at a college or university.', 30),
                  (138, 3, 'boarding_school', 'Boarding school', 'Set at a boarding school.', 40),
                  (139, 3, 'magic_school', 'Magic school', 'Set at a school for magic or special abilities.', 50),
                  (140, 3, 'summer_camp', 'Summer camp', 'Set at a summer camp.', 60),
                  (141, 3, 'small_town_or_countryside', 'Small town or countryside', 'Set in a small town, village or rural area where everyone knows everyone.', 70),
                  (142, 3, 'big_city', 'Big city', 'Set in a large, busy city.', 80),
                  (143, 3, 'suburbs', 'Suburbs', 'Set in suburban neighborhoods.', 90),
                  (144, 3, 'inner_city', 'Inner city', 'Set in poor urban neighborhoods.', 100),
                  (145, 3, 'workplace', 'Workplace', 'Set mainly at a place of work such as an office.', 110),
                  (146, 3, 'hospital', 'Hospital', 'Set in a hospital or clinic, or centred on doctors and nurses.', 120),
                  (147, 3, 'prison', 'Prison', 'Set in a prison or detention facility.', 130),
                  (148, 3, 'military_life', 'Military life', 'Set in the armed forces: bases, units, training or deployments.', 140),
                  (149, 3, 'royalty', 'Royalty', 'Kings, queens, princes or princesses, or life in a palace or royal court.', 150),
                  (150, 3, 'country_house', 'Country house', 'Set in a grand estate, manor or mansion.', 160),
                  (151, 3, 'hotel', 'Hotel', 'Set in a hotel, resort or cruise ship.', 170),
                  (152, 3, 'apartment_building', 'Apartment building', 'Set among the residents of an apartment building.', 180),
                  (153, 3, 'outer_space', 'Outer space', 'Set in space or on other planets, or about space travel and astronomy.', 190),
                  (154, 3, 'post_apocalyptic_world', 'Post-apocalyptic world', 'Set after the collapse of civilization.', 200),
                  (155, 3, 'dystopian_society', 'Dystopian society', 'Set in an oppressive, controlled society.', 210),
                  (156, 3, 'cyberpunk', 'Cyberpunk', 'High-tech, low-life cities ruled by corporations and hackers.', 220),
                  (157, 3, 'road_trip', 'Road trip', 'Characters travel together by road.', 230),
                  (158, 3, 'travel_abroad', 'Travel abroad', 'Characters travel to or live in a foreign country.', 240),
                  (159, 3, 'wilderness', 'Wilderness', 'Set in forests, mountains or remote wild places.', 250),
                  (160, 3, 'frozen_landscape', 'Frozen landscape', 'Set in snow, ice, arctic or antarctic conditions.', 260),
                  (161, 3, 'on_a_train', 'On a train', 'Set mainly aboard a train.', 270),
                  (162, 3, 'desert', 'Desert', 'Set in a desert.', 280),
                  (163, 3, 'jungle', 'Jungle', 'Set in a jungle or rainforest.', 290),
                  (164, 3, 'at_sea', 'At sea', 'Set on ships, boats or submarines, or in the ocean.', 300),
                  (165, 3, 'island', 'Island', 'Set on an island.', 310),
                  (166, 3, 'beach', 'Beach', 'Set at a beach or seaside town.', 320),
                  (167, 4, 'grief', 'Grief', 'Characters cope with the loss of someone they love.', 10),
                  (168, 4, 'class_divide', 'Class divide', 'The gap between rich and poor, or between castes or classes.', 20),
                  (169, 4, 'immigration_and_cultural_identity', 'Immigration and cultural identity', 'Migrants, refugees or diaspora communities, and characters caught between cultures.', 30),
                  (170, 4, 'coming_of_age', 'Coming of age', 'A young person grows up and finds their place in the world.', 40),
                  (171, 4, 'addiction', 'Addiction', 'A character struggles with addiction of any kind.', 50),
                  (172, 4, 'faith', 'Faith', 'Religion, belief or spirituality is a central theme.', 60),
                  (173, 4, 'family_relationships', 'Family relationships', 'Family relationships are the heart of the story.', 70),
                  (174, 4, 'friendship', 'Friendship', 'Friendship is the heart of the story.', 80),
                  (175, 4, 'loneliness', 'Loneliness', 'Characters struggle with isolation and loneliness.', 90),
                  (176, 4, 'mental_health_and_trauma', 'Mental health and trauma', 'Mental illness, trauma, PTSD or survivor''s guilt are central.', 100),
                  (177, 4, 'aging_and_mortality', 'Aging and mortality', 'Growing old and facing death.', 110),
                  (275, 4, 'dementia', 'Dementia', 'A character lives with dementia or Alzheimer''s disease, and its effect on them or their family is central.', 120),
                  (178, 4, 'midlife_crisis', 'Midlife crisis', 'A middle-aged character questions their life.', 130),
                  (179, 4, 'adulting', 'Adulting', 'Young adults figuring out jobs, money and independence.', 140),
                  (180, 4, 'starting_over', 'Starting over', 'A character rebuilds their life, often by moving back to their hometown.', 150),
                  (181, 4, 'redemption_and_forgiveness', 'Redemption and forgiveness', 'A character tries to make up for past wrongs, or characters learn to forgive.', 160),
                  (182, 4, 'justice', 'Justice', 'Characters fight injustice or seek justice.', 170),
                  (183, 4, 'corruption', 'Corruption', 'Corrupt police, politicians or institutions.', 180),
                  (184, 4, 'politics', 'Politics', 'Government, elections and political power.', 190),
                  (185, 4, 'colonialism', 'Colonialism', 'Colonial rule and its aftermath.', 200),
                  (186, 4, 'racial_injustice', 'Racial injustice', 'Racism and the fight for racial equality as a subject.', 210),
                  (187, 4, 'feminism', 'Feminism', 'Women''s rights, sexism and gender equality.', 220),
                  (188, 4, 'lgbtq', 'LGBTQ+', 'LGBTQ+ characters, relationships or experiences are central.', 230),
                  (189, 4, 'disability', 'Disability', 'Disability or neurodivergence is central to a main character''s story.', 240),
                  (190, 4, 'indigenous_peoples', 'Indigenous peoples', 'Indigenous characters, communities or histories.', 250),
                  (191, 4, 'nature_and_environment', 'Nature and environment', 'Animals, the natural world, conservation or climate change as a subject.', 260),
                  (192, 4, 'science_and_discovery', 'Science and discovery', 'Science, invention and discovery as a subject.', 270),
                  (193, 4, 'technology_and_society', 'Technology and society', 'How technology, social media or surveillance shapes people.', 280),
                  (194, 4, 'media_and_propaganda', 'Media and propaganda', 'News, propaganda and manipulation of public opinion.', 290),
                  (195, 4, 'greed_and_ambition', 'Greed and ambition', 'Money, greed or ruthless ambition drive and corrupt the characters.', 300),
                  (196, 4, 'chasing_a_dream', 'Chasing a dream', 'A character pursues a passion or dream against the odds.', 310),
                  (197, 4, 'work_life_balance', 'Work-life balance', 'Career pressures clash with personal life.', 320),
                  (198, 4, 'academic_pressure', 'Academic pressure', 'Exam stress and the pressure to get into top schools.', 330),
                  (199, 4, 'tradition_and_expectations', 'Tradition and expectations', 'Characters push against what family, society or older generations expect of them.', 340),
                  (200, 4, 'honor_and_duty', 'Honor and duty', 'Loyalty, honor and obligation drive the characters.', 350),
                  (201, 4, 'moral_dilemmas', 'Moral dilemmas', 'Characters face hard choices between right and wrong.', 360),
                  (202, 4, 'meaning_of_life', 'Meaning of life', 'Characters grapple with purpose and existence.', 370),
                  (203, 4, 'fate_and_destiny', 'Fate and destiny', 'Characters are bound by fate, or soulmates are destined to meet.', 380),
                  (204, 4, 'toxic_relationships', 'Toxic relationships', 'Manipulative or unhealthy relationships are central.', 390),
                  (205, 4, 'obsession', 'Obsession', 'A character becomes dangerously obsessed with someone or something.', 400),
                  (206, 4, 'self_discovery', 'Self-discovery', 'A character figures out who they are and learns to accept themselves.', 410),
                  (207, 4, 'anti_war', 'Anti-war', 'Shows the futility and human cost of war.', 420),
                  (208, 5, 'feel_good', 'Feel-good', 'Leaves you happy and uplifted.', 10),
                  (209, 5, 'cozy', 'Cozy', 'Gentle, kind-hearted, low-stakes and soothing to watch.', 20),
                  (210, 5, 'lighthearted', 'Lighthearted', 'Breezy and easy, nothing too heavy.', 30),
                  (211, 5, 'whimsical', 'Whimsical', 'Playful, quirky and magical in tone.', 40),
                  (212, 5, 'silly', 'Silly', 'Goofy, over-the-top humor.', 50),
                  (213, 5, 'popcorn_entertainment', 'Popcorn entertainment', 'Big, fun, high-energy, crowd-pleasing entertainment.', 60),
                  (214, 5, 'inspiring', 'Inspiring', 'Characters overcome adversity in a way that motivates you.', 70),
                  (215, 5, 'nostalgic', 'Nostalgic', 'Evokes longing for the past or for childhood.', 80),
                  (216, 5, 'tearjerker', 'Tearjerker', 'Made to move you to tears.', 90),
                  (217, 5, 'melancholic', 'Melancholic', 'Quietly sad and wistful.', 100),
                  (218, 5, 'angst', 'Angst', 'Emotional pain, heartbreak and longing between characters.', 110),
                  (219, 5, 'bleak', 'Bleak', 'Dark, grim and hard to watch, with little hope.', 120),
                  (220, 5, 'gritty', 'Gritty', 'Raw and realistic, with a rough edge.', 130),
                  (221, 5, 'tense', 'Tense', 'Keeps you on the edge of your seat.', 140),
                  (222, 5, 'scary', 'Scary', 'Genuinely frightening.', 150),
                  (223, 5, 'creepy', 'Creepy', 'Eerie, unsettling dread rather than outright fright.', 160),
                  (224, 5, 'disturbing', 'Disturbing', 'Deeply upsetting or messed up.', 170),
                  (225, 5, 'dark_humor', 'Dark humor', 'Finds comedy in death, cruelty or taboo.', 180),
                  (226, 5, 'cringe_comedy', 'Cringe comedy', 'Humor from awkward, embarrassing situations.', 190),
                  (227, 5, 'thought_provoking', 'Thought-provoking', 'Leaves you thinking about big ideas.', 200),
                  (228, 5, 'epic', 'Epic', 'Grand in scale and ambition.', 210),
                  (229, 5, 'swoon_worthy', 'Swoon-worthy', 'Romantic moments built to give you butterflies.', 220),
                  (230, 6, 'mind_bending', 'Mind-bending', 'Plays with reality, perception or logic so that you have to piece it together.', 10),
                  (231, 6, 'psychological', 'Psychological', 'Focuses on characters'' minds, perceptions and manipulation.', 20),
                  (232, 6, 'nonlinear', 'Nonlinear', 'The story jumps around in time, including parallel storylines set in different eras.', 30),
                  (233, 6, 'multiple_perspectives', 'Multiple perspectives', 'The same events are shown from different characters'' points of view.', 40),
                  (234, 6, 'interconnected_stories', 'Interconnected stories', 'Separate storylines that intertwine.', 50),
                  (235, 6, 'anthology', 'Anthology', 'Separate self-contained stories under one title.', 60),
                  (236, 6, 'episodic', 'Episodic', 'Mostly self-contained episodes you can watch in any order.', 70),
                  (237, 6, 'case_of_the_week', 'Case of the week', 'Each episode solves a new case within an ongoing series.', 80),
                  (238, 6, 'limited_series', 'Limited series', 'Only one season exists, it tells a complete story, and no more seasons are planned. Shows with two or more seasons never count.', 90),
                  (239, 6, 'sitcom', 'Sitcom', 'A situation comedy built around recurring characters and settings.', 100),
                  (240, 6, 'sketch_comedy', 'Sketch comedy', 'Series of short comic sketches.', 110),
                  (241, 6, 'slow_burn', 'Slow burn', 'Builds tension or romance gradually.', 120),
                  (242, 6, 'fast_paced', 'Fast-paced', 'Moves quickly with little downtime.', 130),
                  (243, 6, 'real_time', 'Real time', 'Events unfold in real time.', 140),
                  (244, 6, 'single_location', 'Single location', 'Takes place almost entirely in one place.', 150),
                  (245, 6, 'mockumentary', 'Mockumentary', 'Fiction filmed in the style of a documentary.', 160),
                  (246, 6, 'found_footage', 'Found footage', 'Presented as footage recorded by the characters, or told through their phone and computer screens.', 170),
                  (247, 6, 'breaking_the_fourth_wall', 'Breaking the fourth wall', 'Characters speak directly to the audience.', 180),
                  (248, 6, 'musical_numbers', 'Musical numbers', 'Includes song-and-dance sequences, as in many Bollywood films.', 190),
                  (249, 6, 'satire', 'Satire', 'Mocks people, institutions or society to make a point.', 200),
                  (250, 6, 'parody', 'Parody', 'Spoofs a specific genre or work.', 210),
                  (251, 6, 'social_commentary', 'Social commentary', 'Uses its story, sometimes as an allegory, to critique society.', 220),
                  (252, 6, 'noir', 'Noir', 'Moody crime with cynical characters, shadowy morality and fatalism.', 230),
                  (253, 6, 'gothic', 'Gothic', 'Dark, romantic atmosphere with decaying mansions and secrets.', 240),
                  (254, 6, 'melodrama', 'Melodrama', 'Heightened emotion, dramatic reversals and big confrontations.', 250),
                  (255, 6, 'slice_of_life', 'Slice of life', 'Everyday life with little plot.', 260),
                  (256, 6, 'character_study', 'Character study', 'Focused on the inner life of one character.', 270),
                  (257, 6, 'genre_bending', 'Genre-bending', 'Mixes several genres in unexpected ways.', 280),
                  (258, 6, 'absurdist', 'Absurdist', 'Surreal, illogical or bizarre in style.', 290),
                  (259, 6, 'campy', 'Campy', 'Deliberately or entertainingly over-the-top.', 300),
                  (260, 6, 'arthouse', 'Arthouse', 'Artistic, experimental filmmaking, often from the festival circuit.', 310),
                  (261, 7, 'date_night', 'Date night', 'Works well for a couple to watch together.', 10),
                  (262, 7, 'good_with_friends', 'Good with friends', 'Fun to watch and react to as a group.', 20),
                  (263, 7, 'background_watching', 'Background watching', 'Easy to follow while doing something else.', 30),
                  (264, 7, 'needs_full_attention', 'Needs full attention', 'Complex enough that you need to focus.', 40),
                  (265, 7, 'bingeable', 'Bingeable', 'One continuous story across episodes, with cliffhangers or hooks that make you want the next one. Episodic shows and sitcoms whose episodes stand alone do not count.', 50),
                  (266, 7, 'christmas_watch', 'Christmas watch', 'Set at or centered on Christmas or the holiday season.', 60),
                  (267, 7, 'halloween_watch', 'Halloween watch', 'Spooky fun suited to Halloween.', 70),
                  (276, 7, 'festivals_and_holidays', 'Festivals and holidays', 'Set around a holiday or festival other than Christmas or Halloween, such as Day of the Dead, Diwali, Lunar New Year, Eid or Thanksgiving.', 80),
                  (268, 8, 'major_character_dies', 'Major character dies', 'The protagonist, their love interest or another major character dies.', 10),
                  (269, 8, 'villain_wins', 'Villain wins', 'The antagonist succeeds by the end.', 20),
                  (270, 8, 'unreliable_narrator', 'Unreliable narrator', 'The story is told by a narrator whose account turns out to be misleading.', 30),
                  (271, 8, 'twist_ending', 'Twist ending', 'The ending reveals something that changes your understanding of the story.', 40)
                ON CONFLICT (slug) DO UPDATE SET tag_category_id = EXCLUDED.tag_category_id, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                UPDATE catalog.tag SET is_active = false WHERE slug NOT IN (
                  'love_triangle', 'enemies_to_lovers', 'friends_to_lovers', 'second_chance_romance', 'fake_relationship', 'arranged_marriage', 'forbidden_love', 'cinderella_romance', 'age_gap_romance', 'workplace_romance', 'holiday_romance', 'first_love', 'unrequited_love', 'modern_dating', 'wedding', 'meet_the_parents', 'marriage_in_crisis', 'unexpected_pregnancy', 'secret_identity', 'undercover', 'mistaken_identity', 'body_swap', 'twins', 'long_lost_relative', 'family_secrets', 'inheritance_battle', 'memory_loss', 'time_travel', 'time_loop', 'parallel_worlds', 'transported_to_another_world', 'reincarnation', 'alternate_history', 'heists_and_cons', 'one_last_job', 'revenge', 'quest', 'survival', 'escape', 'on_the_run', 'chase', 'framed_for_a_crime', 'whodunit', 'serial_killer', 'cold_case', 'courtroom_trial', 'conspiracy', 'power_struggle', 'espionage', 'organized_crime_and_drugs', 'vigilante_justice', 'rebellion_and_oppression', 'alien_invasion', 'first_contact', 'zombies', 'pandemic', 'natural_disaster', 'giant_monsters', 'animal_attack', 'dinosaurs', 'ghosts', 'demonic_possession', 'vampires', 'werewolves', 'magic', 'mythical_creatures', 'gods_and_deities', 'afterlife', 'curse', 'cult', 'slasher', 'home_invasion', 'folk_horror', 'chosen_one', 'cultivation', 'superpowers', 'mecha', 'magical_girl', 'ai_and_robots', 'virtual_worlds', 'experiment_gone_wrong', 'hypnosis_or_mind_control', 'competition', 'underdog', 'rags_to_riches', 'rise_to_fame', 'fish_out_of_water', 'found_family', 'mismatched_partners', 'team_on_a_mission', 'bucket_list', 'investigative_journalism', 'food_and_cooking', 'dance', 'artists', 'show_business', 'idols_and_pop_stars', 'fashion_world', 'business_and_finance', 'gambling', 'street_racing', 'makeovers_and_renovation', 'animal_companion', 'samurai_and_ninjas', 'pirates', 'missing_person', 'deadly_game', 'monster_hunters', 'hackers', 'school_club', 'betrayal', 'strong_female_lead', 'antihero', 'villain_protagonist', 'sympathetic_villain', 'ensemble_cast', 'reluctant_hero', 'one_man_army', 'genius', 'detectives_and_police', 'assassin', 'military_veteran', 'teacher', 'mentor_and_protege', 'rich_heir', 'bad_boy', 'grumpy_and_sunshine', 'mean_girls', 'misfits_and_outcasts', 'single_parent', 'parent_and_child', 'siblings', 'orphan', 'talking_animals', 'femme_fatale', 'lovable_rogue', 'criminal_protagonist', 'high_school', 'primary_school', 'university', 'boarding_school', 'magic_school', 'summer_camp', 'small_town_or_countryside', 'big_city', 'suburbs', 'inner_city', 'workplace', 'hospital', 'prison', 'military_life', 'royalty', 'country_house', 'hotel', 'apartment_building', 'outer_space', 'post_apocalyptic_world', 'dystopian_society', 'cyberpunk', 'road_trip', 'travel_abroad', 'wilderness', 'frozen_landscape', 'on_a_train', 'desert', 'jungle', 'at_sea', 'island', 'beach', 'grief', 'class_divide', 'immigration_and_cultural_identity', 'coming_of_age', 'addiction', 'faith', 'family_relationships', 'friendship', 'loneliness', 'mental_health_and_trauma', 'aging_and_mortality', 'dementia', 'midlife_crisis', 'adulting', 'starting_over', 'redemption_and_forgiveness', 'justice', 'corruption', 'politics', 'colonialism', 'racial_injustice', 'feminism', 'lgbtq', 'disability', 'indigenous_peoples', 'nature_and_environment', 'science_and_discovery', 'technology_and_society', 'media_and_propaganda', 'greed_and_ambition', 'chasing_a_dream', 'work_life_balance', 'academic_pressure', 'tradition_and_expectations', 'honor_and_duty', 'moral_dilemmas', 'meaning_of_life', 'fate_and_destiny', 'toxic_relationships', 'obsession', 'self_discovery', 'anti_war', 'feel_good', 'cozy', 'lighthearted', 'whimsical', 'silly', 'popcorn_entertainment', 'inspiring', 'nostalgic', 'tearjerker', 'melancholic', 'angst', 'bleak', 'gritty', 'tense', 'scary', 'creepy', 'disturbing', 'dark_humor', 'cringe_comedy', 'thought_provoking', 'epic', 'swoon_worthy', 'mind_bending', 'psychological', 'nonlinear', 'multiple_perspectives', 'interconnected_stories', 'anthology', 'episodic', 'case_of_the_week', 'limited_series', 'sitcom', 'sketch_comedy', 'slow_burn', 'fast_paced', 'real_time', 'single_location', 'mockumentary', 'found_footage', 'breaking_the_fourth_wall', 'musical_numbers', 'satire', 'parody', 'social_commentary', 'noir', 'gothic', 'melodrama', 'slice_of_life', 'character_study', 'genre_bending', 'absurdist', 'campy', 'arthouse', 'date_night', 'good_with_friends', 'background_watching', 'needs_full_attention', 'bingeable', 'christmas_watch', 'halloween_watch', 'festivals_and_holidays', 'major_character_dies', 'villain_wins', 'unreliable_narrator', 'twist_ending');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restores the vocabulary of AddVocabularyLookupsAndTitleClassification. Choices that were merged cannot
            // be split again: choices on gore stay on graphic violence, and slurs and hate speech goes back to racist
            // abuse.
            migrationBuilder.Sql("""
                DELETE FROM catalog.title_tag WHERE tag_id BETWEEN 272 AND 276;
                DELETE FROM catalog.tag WHERE tag_id BETWEEN 272 AND 276;
                """);

            migrationBuilder.Sql("""
                INSERT INTO catalog.tag (tag_id, tag_category_id, slug, label, description, sort_order) VALUES
                  (1, 1, 'love_triangle', 'Love triangle', 'Three characters are romantically entangled, with one torn between two others.', 10),
                  (2, 1, 'enemies_to_lovers', 'Enemies to lovers', 'Two characters who start as rivals or enemies fall in love over the course of the story.', 20),
                  (3, 1, 'friends_to_lovers', 'Friends to lovers', 'Close friends gradually become a couple.', 30),
                  (4, 1, 'second_chance_romance', 'Second chance romance', 'A former couple reconnect and try again.', 40),
                  (5, 1, 'fake_relationship', 'Fake relationship', 'Two people fake a relationship or enter a marriage of convenience, and real feelings develop.', 50),
                  (6, 1, 'arranged_marriage', 'Arranged marriage', 'Families arrange a marriage between the main characters.', 60),
                  (7, 1, 'forbidden_love', 'Forbidden love', 'A romance opposed by family, society, religion or rules.', 70),
                  (8, 1, 'cinderella_romance', 'Cinderella romance', 'A romance between someone ordinary or poor and someone rich or powerful.', 80),
                  (9, 1, 'age_gap_romance', 'Age-gap romance', 'A romance with a significant age difference between the partners.', 90),
                  (10, 1, 'workplace_romance', 'Workplace romance', 'Coworkers, or a boss and employee, fall in love.', 100),
                  (11, 1, 'holiday_romance', 'Holiday romance', 'A romance that starts on a trip or vacation.', 110),
                  (12, 1, 'first_love', 'First love', 'A character experiences their first love.', 120),
                  (13, 1, 'unrequited_love', 'Unrequited love', 'One character loves someone who does not love them back.', 130),
                  (14, 1, 'modern_dating', 'Modern dating', 'The ups and downs of dating today, including dating apps and singles life.', 140),
                  (15, 1, 'wedding', 'Wedding', 'A wedding, or the run-up to one, is central to the story.', 150),
                  (16, 1, 'marriage_in_crisis', 'Marriage in crisis', 'A married couple struggles, separates or divorces.', 160),
                  (17, 1, 'unexpected_pregnancy', 'Unexpected pregnancy', 'An unplanned pregnancy drives the story.', 170),
                  (18, 1, 'secret_identity', 'Secret identity', 'A character hides who they really are from others.', 180),
                  (19, 1, 'undercover', 'Undercover', 'A character infiltrates a group while pretending to be someone else.', 190),
                  (20, 1, 'mistaken_identity', 'Mistaken identity', 'A character is mistaken for someone else, driving the plot.', 200),
                  (21, 1, 'body_swap', 'Body swap', 'Characters wake up in each other''s bodies.', 210),
                  (22, 1, 'twins', 'Twins', 'Twins or look-alikes are central, including double roles.', 220),
                  (23, 1, 'long_lost_relative', 'Long-lost relative', 'A hidden or lost family member is revealed or reunited.', 230),
                  (24, 1, 'family_secrets', 'Family secrets', 'Hidden truths in a family drive the story.', 240),
                  (25, 1, 'inheritance_battle', 'Inheritance battle', 'Relatives or rivals fight over a fortune, company or succession.', 250),
                  (26, 1, 'memory_loss', 'Memory loss', 'A character loses, erases or recovers memories.', 260),
                  (27, 1, 'time_travel', 'Time travel', 'Characters travel to the past or future.', 270),
                  (28, 1, 'time_loop', 'Time loop', 'A character relives the same stretch of time again and again.', 280),
                  (29, 1, 'parallel_worlds', 'Parallel worlds', 'Characters encounter alternate versions of reality.', 290),
                  (30, 1, 'transported_to_another_world', 'Transported to another world', 'A character is pulled from our world into a fantasy or game world.', 300),
                  (31, 1, 'reincarnation', 'Reincarnation', 'A character is reborn or remembers past lives.', 310),
                  (32, 1, 'alternate_history', 'Alternate history', 'History plays out differently from how it really happened.', 320),
                  (33, 1, 'heists_and_cons', 'Heists and cons', 'A crew or schemer plans an elaborate theft, scam or con.', 330),
                  (34, 1, 'one_last_job', 'One last job', 'A retired professional is pulled back for a final mission.', 340),
                  (35, 1, 'revenge', 'Revenge', 'A character seeks vengeance for a wrong.', 350),
                  (36, 1, 'quest', 'Quest', 'Characters journey to find or achieve something, including treasure hunts and searches for lost artifacts.', 360),
                  (37, 1, 'survival', 'Survival', 'Characters struggle to stay alive against nature or circumstance.', 370),
                  (38, 1, 'escape', 'Escape', 'Characters try to break out of captivity or a trap.', 380),
                  (39, 1, 'on_the_run', 'On the run', 'A character flees from pursuers or the law.', 390),
                  (40, 1, 'framed_for_a_crime', 'Framed for a crime', 'A character is wrongly accused and must clear their name.', 400),
                  (41, 1, 'whodunit', 'Whodunit', 'Characters work out which of several suspects committed a crime.', 410),
                  (42, 1, 'serial_killer', 'Serial killer', 'A serial killer is hunted, or is a central character.', 420),
                  (43, 1, 'cold_case', 'Cold case', 'An old unsolved case is reopened.', 430),
                  (44, 1, 'courtroom_trial', 'Courtroom trial', 'A trial or legal battle is central.', 440),
                  (45, 1, 'conspiracy', 'Conspiracy', 'Characters uncover a hidden plot or a shadowy organization pulling the strings.', 450),
                  (46, 1, 'power_struggle', 'Power struggle', 'Factions scheme and fight for control of a throne, family, company or state.', 460),
                  (47, 1, 'espionage', 'Espionage', 'Spies, secret agents and intelligence operations.', 470),
                  (48, 1, 'organized_crime_and_drugs', 'Organized crime and drugs', 'Mafia families, gangs, cartels or the drug trade are central.', 480),
                  (49, 1, 'vigilante_justice', 'Vigilante justice', 'A character takes the law into their own hands.', 490),
                  (50, 1, 'rebellion_and_oppression', 'Rebellion and oppression', 'People live under tyranny or a ruling power and fight back against it.', 500),
                  (51, 1, 'alien_invasion', 'Alien invasion', 'Aliens attack or invade Earth.', 510),
                  (52, 1, 'first_contact', 'First contact', 'Humans meet alien life for the first time.', 520),
                  (53, 1, 'zombies', 'Zombies', 'The dead rise and spread.', 530),
                  (54, 1, 'pandemic', 'Pandemic', 'A deadly disease outbreak threatens society.', 540),
                  (55, 1, 'natural_disaster', 'Natural disaster', 'An earthquake, flood, storm, volcano or other disaster drives the story.', 550),
                  (56, 1, 'giant_monsters', 'Giant monsters', 'Huge creatures threaten cities or the world.', 560),
                  (57, 1, 'animal_attack', 'Animal attack', 'Dangerous animals hunt or attack people.', 570),
                  (58, 1, 'dinosaurs', 'Dinosaurs', 'Dinosaurs appear as a central element.', 580),
                  (59, 1, 'ghosts', 'Ghosts', 'Ghosts, spirits or hauntings.', 590),
                  (60, 1, 'demonic_possession', 'Demonic possession', 'A person is possessed by a demon or evil spirit.', 600),
                  (61, 1, 'vampires', 'Vampires', 'Vampires are central characters or threats.', 610),
                  (62, 1, 'werewolves', 'Werewolves', 'Werewolves or human-animal shapeshifters.', 620),
                  (63, 1, 'magic', 'Magic', 'Characters use magic, spells or witchcraft.', 630),
                  (64, 1, 'mythical_creatures', 'Mythical creatures', 'Dragons, fairies, gumiho, yokai and other creatures of legend.', 640),
                  (65, 1, 'gods_and_deities', 'Gods and deities', 'Gods, demigods or divine beings are characters.', 650),
                  (66, 1, 'afterlife', 'Afterlife', 'Stories set in or about life after death.', 660),
                  (67, 1, 'curse', 'Curse', 'A character or place is under a curse.', 670),
                  (68, 1, 'cult', 'Cult', 'A cult or sect is central to the story.', 680),
                  (69, 1, 'slasher', 'Slasher', 'A masked or relentless killer stalks and kills a group of victims.', 690),
                  (70, 1, 'home_invasion', 'Home invasion', 'Intruders break into a home and terrorise its occupants.', 700),
                  (71, 1, 'folk_horror', 'Folk horror', 'Horror rooted in rural communities, rituals and old beliefs.', 710),
                  (72, 1, 'chosen_one', 'Chosen one', 'A character is destined or prophesied to save the world.', 720),
                  (73, 1, 'cultivation', 'Cultivation', 'Characters train to gain spiritual power or immortality, as in xianxia dramas.', 730),
                  (74, 1, 'superpowers', 'Superpowers', 'Characters have extraordinary abilities, outside or inside the superhero tradition.', 740),
                  (75, 1, 'mecha', 'Mecha', 'Giant piloted robots.', 750),
                  (76, 1, 'magical_girl', 'Magical girl', 'Girls transform to fight evil with magical powers.', 760),
                  (77, 1, 'ai_and_robots', 'AI and robots', 'Artificial intelligence, robots or androids are central.', 770),
                  (78, 1, 'virtual_worlds', 'Virtual worlds', 'Characters live in or enter a simulation, game world or virtual reality.', 780),
                  (79, 1, 'experiment_gone_wrong', 'Experiment gone wrong', 'A scientific experiment creates danger.', 790),
                  (80, 1, 'competition', 'Competition', 'A contest or tournament structures the story.', 800),
                  (81, 1, 'underdog', 'Underdog', 'An unlikely competitor or team fights against the odds.', 810),
                  (82, 1, 'rags_to_riches', 'Rags to riches', 'A character rises from poverty to wealth or success.', 820),
                  (83, 1, 'rise_to_fame', 'Rise to fame', 'A character pursues or achieves fame and celebrity.', 830),
                  (84, 1, 'fish_out_of_water', 'Fish out of water', 'A character is thrown into an unfamiliar world.', 840),
                  (85, 1, 'found_family', 'Found family', 'Unrelated people form a family-like bond.', 850),
                  (86, 1, 'mismatched_partners', 'Mismatched partners', 'Two very different people must work together.', 860),
                  (87, 1, 'team_on_a_mission', 'Team on a mission', 'A team is assembled for a dangerous mission.', 870),
                  (88, 1, 'bucket_list', 'Bucket list', 'A character sets out to do things before they die or before time runs out.', 880),
                  (89, 1, 'investigative_journalism', 'Investigative journalism', 'Reporters dig into a story.', 890),
                  (90, 1, 'food_and_cooking', 'Food and cooking', 'Cooking, chefs, restaurants or food culture are central.', 900),
                  (91, 1, 'dance', 'Dance', 'Dancing, dancers or a dance competition is central.', 910),
                  (92, 1, 'artists', 'Artists', 'Painters, writers or other artists and their creative work.', 920),
                  (93, 1, 'show_business', 'Show business', 'The film, TV or theater industry behind the scenes.', 930),
                  (94, 1, 'idols_and_pop_stars', 'Idols and pop stars', 'Pop idols, K-pop or J-pop groups and the idol industry.', 940),
                  (95, 1, 'fashion_world', 'Fashion world', 'The fashion industry, designers and models.', 950),
                  (96, 1, 'business_and_finance', 'Business and finance', 'Companies, founders, banks, stock markets and corporate battles.', 960),
                  (97, 1, 'gambling', 'Gambling', 'Casinos, poker or high-stakes betting.', 970),
                  (98, 1, 'street_racing', 'Street racing', 'Fast cars, illegal races and car culture.', 980),
                  (99, 1, 'makeovers_and_renovation', 'Makeovers and renovation', 'Transforming a person, home or business.', 990),
                  (100, 1, 'animal_companion', 'Animal companion', 'A bond between a person and an animal, such as a dog or horse, is central.', 1000),
                  (101, 1, 'samurai_and_ninjas', 'Samurai and ninjas', 'Samurai, ronin or ninja are central characters.', 1010),
                  (102, 1, 'pirates', 'Pirates', 'Pirates and life at sea outside the law.', 1020),
                  (103, 1, 'missing_person', 'Missing person', 'The search for someone who has vanished drives the story.', 1030),
                  (104, 1, 'deadly_game', 'Deadly game', 'Characters are forced into a game or contest where losers die.', 1040),
                  (105, 1, 'monster_hunters', 'Monster hunters', 'Characters hunt demons, monsters or supernatural threats.', 1050),
                  (106, 1, 'hackers', 'Hackers', 'Hacking or cybercrime is central.', 1060),
                  (107, 1, 'school_club', 'School club', 'Members of a school club or team pursue a shared activity.', 1070),
                  (108, 1, 'betrayal', 'Betrayal', 'A trusted ally turns against a character.', 1080),
                  (109, 2, 'strong_female_lead', 'Strong female lead', 'A capable, determined woman drives the story.', 10),
                  (110, 2, 'antihero', 'Antihero', 'The protagonist is morally grey or lacks conventional heroic qualities, but we still root for them.', 20),
                  (111, 2, 'villain_protagonist', 'Villain protagonist', 'The main character is the bad guy.', 30),
                  (112, 2, 'sympathetic_villain', 'Sympathetic villain', 'The antagonist has understandable motives or a tragic backstory.', 40),
                  (113, 2, 'ensemble_cast', 'Ensemble cast', 'A large group of characters share the spotlight.', 50),
                  (114, 2, 'reluctant_hero', 'Reluctant hero', 'An ordinary person is pulled into extraordinary events and has to rise to them.', 60),
                  (115, 2, 'one_man_army', 'One-man army', 'A lone, highly skilled fighter takes on overwhelming numbers.', 70),
                  (116, 2, 'genius', 'Genius', 'A character with exceptional intellect or talent.', 80),
                  (117, 2, 'detectives_and_police', 'Detectives and police', 'Detectives, police officers or private investigators lead the story.', 90),
                  (118, 2, 'assassin', 'Assassin', 'A professional killer is a central character.', 100),
                  (119, 2, 'military_veteran', 'Military veteran', 'A former soldier adjusting to life after service.', 110),
                  (120, 2, 'teacher', 'Teacher', 'A teacher and their students are central.', 120),
                  (121, 2, 'mentor_and_protege', 'Mentor and protégé', 'An experienced guide trains a student.', 130),
                  (122, 2, 'rich_heir', 'Rich heir', 'A wealthy heir or heiress, such as a chaebol heir.', 140),
                  (123, 2, 'bad_boy', 'Bad boy', 'A rebellious, dangerous love interest.', 150),
                  (124, 2, 'grumpy_and_sunshine', 'Grumpy and sunshine', 'A grumpy, cold or aloof character is paired with a warm, cheerful one and slowly thaws.', 160),
                  (125, 2, 'mean_girls', 'Mean girls', 'A clique of popular, cruel girls.', 170),
                  (126, 2, 'misfits_and_outcasts', 'Misfits and outcasts', 'Outsiders who do not fit in.', 180),
                  (127, 2, 'single_parent', 'Single parent', 'A single mother or father raising children.', 190),
                  (128, 2, 'parent_and_child', 'Parent and child', 'The relationship between parents and children, including the joys and struggles of raising kids.', 200),
                  (129, 2, 'siblings', 'Siblings', 'The bond or rivalry between siblings is central.', 210),
                  (130, 2, 'orphan', 'Orphan', 'A main character is an orphan.', 220),
                  (131, 2, 'talking_animals', 'Talking animals', 'Animals who talk and act as characters.', 230),
                  (132, 2, 'femme_fatale', 'Femme fatale', 'A seductive, dangerous woman who leads others into trouble.', 240),
                  (133, 2, 'lovable_rogue', 'Lovable rogue', 'A charming scoundrel with a good heart underneath.', 250),
                  (134, 2, 'criminal_protagonist', 'Criminal protagonist', 'The protagonist is a criminal.', 260),
                  (135, 3, 'high_school', 'High school', 'Set mainly in or around a high school or secondary school.', 10),
                  (136, 3, 'primary_school', 'Primary school', 'Set in an elementary, primary or middle school.', 20),
                  (137, 3, 'university', 'University', 'Set at a college or university.', 30),
                  (138, 3, 'boarding_school', 'Boarding school', 'Set at a boarding school.', 40),
                  (139, 3, 'magic_school', 'Magic school', 'Set at a school for magic or special abilities.', 50),
                  (140, 3, 'summer_camp', 'Summer camp', 'Set at a summer camp.', 60),
                  (141, 3, 'small_town_or_countryside', 'Small town or countryside', 'Set in a small town, village or rural area where everyone knows everyone.', 70),
                  (142, 3, 'big_city', 'Big city', 'Set in a large, busy city.', 80),
                  (143, 3, 'suburbs', 'Suburbs', 'Set in suburban neighborhoods.', 90),
                  (144, 3, 'inner_city', 'Inner city', 'Set in poor urban neighborhoods.', 100),
                  (145, 3, 'workplace', 'Workplace', 'Set mainly at a place of work such as an office.', 110),
                  (146, 3, 'hospital', 'Hospital', 'Set in a hospital or clinic, or centred on doctors and nurses.', 120),
                  (147, 3, 'prison', 'Prison', 'Set in a prison or detention facility.', 130),
                  (148, 3, 'military_life', 'Military life', 'Set in the armed forces: bases, units, training or deployments.', 140),
                  (149, 3, 'royalty', 'Royalty', 'Kings, queens, princes or princesses, or life in a palace or royal court.', 150),
                  (150, 3, 'country_house', 'Country house', 'Set in a grand estate, manor or mansion.', 160),
                  (151, 3, 'hotel', 'Hotel', 'Set in a hotel, resort or cruise ship.', 170),
                  (152, 3, 'apartment_building', 'Apartment building', 'Set among the residents of an apartment building.', 180),
                  (153, 3, 'outer_space', 'Outer space', 'Set in space or on other planets, or about space travel and astronomy.', 190),
                  (154, 3, 'post_apocalyptic_world', 'Post-apocalyptic world', 'Set after the collapse of civilization.', 200),
                  (155, 3, 'dystopian_society', 'Dystopian society', 'Set in an oppressive, controlled society.', 210),
                  (156, 3, 'cyberpunk', 'Cyberpunk', 'High-tech, low-life cities ruled by corporations and hackers.', 220),
                  (157, 3, 'road_trip', 'Road trip', 'Characters travel together by road.', 230),
                  (158, 3, 'travel_abroad', 'Travel abroad', 'Characters travel to or live in a foreign country.', 240),
                  (159, 3, 'wilderness', 'Wilderness', 'Set in forests, mountains or remote wild places.', 250),
                  (160, 3, 'frozen_landscape', 'Frozen landscape', 'Set in snow, ice, arctic or antarctic conditions.', 260),
                  (161, 3, 'on_a_train', 'On a train', 'Set mainly aboard a train.', 270),
                  (162, 3, 'desert', 'Desert', 'Set in a desert.', 280),
                  (163, 3, 'jungle', 'Jungle', 'Set in a jungle or rainforest.', 290),
                  (164, 3, 'at_sea', 'At sea', 'Set on ships, boats or submarines, or in the ocean.', 300),
                  (165, 3, 'island', 'Island', 'Set on an island.', 310),
                  (166, 3, 'beach', 'Beach', 'Set at a beach or seaside town.', 320),
                  (167, 4, 'grief', 'Grief', 'Characters cope with the loss of someone they love.', 10),
                  (168, 4, 'class_divide', 'Class divide', 'The gap between rich and poor, or between castes or classes.', 20),
                  (169, 4, 'immigration_and_cultural_identity', 'Immigration and cultural identity', 'Migrants, refugees or diaspora communities, and characters caught between cultures.', 30),
                  (170, 4, 'coming_of_age', 'Coming of age', 'A young person grows up and finds their place in the world.', 40),
                  (171, 4, 'addiction', 'Addiction', 'A character struggles with addiction of any kind.', 50),
                  (172, 4, 'faith', 'Faith', 'Religion, belief or spirituality is a central theme.', 60),
                  (173, 4, 'family_relationships', 'Family relationships', 'Family relationships are the heart of the story.', 70),
                  (174, 4, 'friendship', 'Friendship', 'Friendship is the heart of the story.', 80),
                  (175, 4, 'loneliness', 'Loneliness', 'Characters struggle with isolation and loneliness.', 90),
                  (176, 4, 'mental_health_and_trauma', 'Mental health and trauma', 'Mental illness, trauma, PTSD or survivor''s guilt are central.', 100),
                  (177, 4, 'aging_and_mortality', 'Aging and mortality', 'Growing old and facing death.', 110),
                  (178, 4, 'midlife_crisis', 'Midlife crisis', 'A middle-aged character questions their life.', 120),
                  (179, 4, 'adulting', 'Adulting', 'Young adults figuring out jobs, money and independence.', 130),
                  (180, 4, 'starting_over', 'Starting over', 'A character rebuilds their life, often by moving back to their hometown.', 140),
                  (181, 4, 'redemption_and_forgiveness', 'Redemption and forgiveness', 'A character tries to make up for past wrongs, or characters learn to forgive.', 150),
                  (182, 4, 'justice', 'Justice', 'Characters fight injustice or seek justice.', 160),
                  (183, 4, 'corruption', 'Corruption', 'Corrupt police, politicians or institutions.', 170),
                  (184, 4, 'politics', 'Politics', 'Government, elections and political power.', 180),
                  (185, 4, 'colonialism', 'Colonialism', 'Colonial rule and its aftermath.', 190),
                  (186, 4, 'racial_injustice', 'Racial injustice', 'Racism and the fight for racial equality as a subject.', 200),
                  (187, 4, 'feminism', 'Feminism', 'Women''s rights, sexism and gender equality.', 210),
                  (188, 4, 'lgbtq', 'LGBTQ+', 'LGBTQ+ characters, relationships or experiences are central.', 220),
                  (189, 4, 'disability', 'Disability', 'Disability or neurodivergence is central to a main character''s story.', 230),
                  (190, 4, 'indigenous_peoples', 'Indigenous peoples', 'Indigenous characters, communities or histories.', 240),
                  (191, 4, 'nature_and_environment', 'Nature and environment', 'Animals, the natural world, conservation or climate change as a subject.', 250),
                  (192, 4, 'science_and_discovery', 'Science and discovery', 'Science, invention and discovery as a subject.', 260),
                  (193, 4, 'technology_and_society', 'Technology and society', 'How technology, social media or surveillance shapes people.', 270),
                  (194, 4, 'media_and_propaganda', 'Media and propaganda', 'News, propaganda and manipulation of public opinion.', 280),
                  (195, 4, 'greed_and_ambition', 'Greed and ambition', 'Money, greed or ruthless ambition drive and corrupt the characters.', 290),
                  (196, 4, 'chasing_a_dream', 'Chasing a dream', 'A character pursues a passion or dream against the odds.', 300),
                  (197, 4, 'work_life_balance', 'Work-life balance', 'Career pressures clash with personal life.', 310),
                  (198, 4, 'academic_pressure', 'Academic pressure', 'Exam stress and the pressure to get into top schools.', 320),
                  (199, 4, 'tradition_and_expectations', 'Tradition and expectations', 'Characters push against what family, society or older generations expect of them.', 330),
                  (200, 4, 'honor_and_duty', 'Honor and duty', 'Loyalty, honor and obligation drive the characters.', 340),
                  (201, 4, 'moral_dilemmas', 'Moral dilemmas', 'Characters face hard choices between right and wrong.', 350),
                  (202, 4, 'meaning_of_life', 'Meaning of life', 'Characters grapple with purpose and existence.', 360),
                  (203, 4, 'fate_and_destiny', 'Fate and destiny', 'Characters are bound by fate, or soulmates are destined to meet.', 370),
                  (204, 4, 'toxic_relationships', 'Toxic relationships', 'Manipulative or unhealthy relationships are central.', 380),
                  (205, 4, 'obsession', 'Obsession', 'A character becomes dangerously obsessed with someone or something.', 390),
                  (206, 4, 'self_discovery', 'Self-discovery', 'A character figures out who they are and learns to accept themselves.', 400),
                  (207, 4, 'anti_war', 'Anti-war', 'Shows the futility and human cost of war.', 410),
                  (208, 5, 'feel_good', 'Feel-good', 'Leaves you happy and uplifted.', 10),
                  (209, 5, 'cozy', 'Cozy', 'Gentle, kind-hearted, low-stakes and soothing to watch.', 20),
                  (210, 5, 'lighthearted', 'Lighthearted', 'Breezy and easy, nothing too heavy.', 30),
                  (211, 5, 'whimsical', 'Whimsical', 'Playful, quirky and magical in tone.', 40),
                  (212, 5, 'silly', 'Silly', 'Goofy, over-the-top humor.', 50),
                  (213, 5, 'popcorn_entertainment', 'Popcorn entertainment', 'Big, fun, high-energy, crowd-pleasing entertainment.', 60),
                  (214, 5, 'inspiring', 'Inspiring', 'Characters overcome adversity in a way that motivates you.', 70),
                  (215, 5, 'nostalgic', 'Nostalgic', 'Evokes longing for the past or for childhood.', 80),
                  (216, 5, 'tearjerker', 'Tearjerker', 'Made to move you to tears.', 90),
                  (217, 5, 'melancholic', 'Melancholic', 'Quietly sad and wistful.', 100),
                  (218, 5, 'angst', 'Angst', 'Emotional pain, heartbreak and longing between characters.', 110),
                  (219, 5, 'bleak', 'Bleak', 'Dark, grim and hard to watch, with little hope.', 120),
                  (220, 5, 'gritty', 'Gritty', 'Raw and realistic, with a rough edge.', 130),
                  (221, 5, 'tense', 'Tense', 'Keeps you on the edge of your seat.', 140),
                  (222, 5, 'scary', 'Scary', 'Genuinely frightening.', 150),
                  (223, 5, 'creepy', 'Creepy', 'Eerie, unsettling dread rather than outright fright.', 160),
                  (224, 5, 'disturbing', 'Disturbing', 'Deeply upsetting or messed up.', 170),
                  (225, 5, 'dark_humor', 'Dark humor', 'Finds comedy in death, cruelty or taboo.', 180),
                  (226, 5, 'cringe_comedy', 'Cringe comedy', 'Humor from awkward, embarrassing situations.', 190),
                  (227, 5, 'thought_provoking', 'Thought-provoking', 'Leaves you thinking about big ideas.', 200),
                  (228, 5, 'epic', 'Epic', 'Grand in scale and ambition.', 210),
                  (229, 5, 'swoon_worthy', 'Swoon-worthy', 'Romantic moments built to give you butterflies.', 220),
                  (230, 6, 'mind_bending', 'Mind-bending', 'Plays with reality, perception or logic so that you have to piece it together.', 10),
                  (231, 6, 'psychological', 'Psychological', 'Focuses on characters'' minds, perceptions and manipulation.', 20),
                  (232, 6, 'nonlinear', 'Nonlinear', 'The story jumps around in time, including parallel storylines set in different eras.', 30),
                  (233, 6, 'multiple_perspectives', 'Multiple perspectives', 'The same events are shown from different characters'' points of view.', 40),
                  (234, 6, 'interconnected_stories', 'Interconnected stories', 'Separate storylines that intertwine.', 50),
                  (235, 6, 'anthology', 'Anthology', 'Separate self-contained stories under one title.', 60),
                  (236, 6, 'episodic', 'Episodic', 'Mostly self-contained episodes you can watch in any order.', 70),
                  (237, 6, 'case_of_the_week', 'Case of the week', 'Each episode solves a new case within an ongoing series.', 80),
                  (238, 6, 'limited_series', 'Limited series', 'A complete story told in one season with no planned continuation.', 90),
                  (239, 6, 'sitcom', 'Sitcom', 'A situation comedy built around recurring characters and settings.', 100),
                  (240, 6, 'sketch_comedy', 'Sketch comedy', 'Series of short comic sketches.', 110),
                  (241, 6, 'slow_burn', 'Slow burn', 'Builds tension or romance gradually.', 120),
                  (242, 6, 'fast_paced', 'Fast-paced', 'Moves quickly with little downtime.', 130),
                  (243, 6, 'real_time', 'Real time', 'Events unfold in real time.', 140),
                  (244, 6, 'single_location', 'Single location', 'Takes place almost entirely in one place.', 150),
                  (245, 6, 'mockumentary', 'Mockumentary', 'Fiction filmed in the style of a documentary.', 160),
                  (246, 6, 'found_footage', 'Found footage', 'Presented as footage recorded by the characters, or told through their phone and computer screens.', 170),
                  (247, 6, 'breaking_the_fourth_wall', 'Breaking the fourth wall', 'Characters speak directly to the audience.', 180),
                  (248, 6, 'musical_numbers', 'Musical numbers', 'Includes song-and-dance sequences, as in many Bollywood films.', 190),
                  (249, 6, 'satire', 'Satire', 'Mocks people, institutions or society to make a point.', 200),
                  (250, 6, 'parody', 'Parody', 'Spoofs a specific genre or work.', 210),
                  (251, 6, 'social_commentary', 'Social commentary', 'Uses its story, sometimes as an allegory, to critique society.', 220),
                  (252, 6, 'noir', 'Noir', 'Moody crime with cynical characters, shadowy morality and fatalism.', 230),
                  (253, 6, 'gothic', 'Gothic', 'Dark, romantic atmosphere with decaying mansions and secrets.', 240),
                  (254, 6, 'melodrama', 'Melodrama', 'Heightened emotion, dramatic reversals and big confrontations.', 250),
                  (255, 6, 'slice_of_life', 'Slice of life', 'Everyday life with little plot.', 260),
                  (256, 6, 'character_study', 'Character study', 'Focused on the inner life of one character.', 270),
                  (257, 6, 'genre_bending', 'Genre-bending', 'Mixes several genres in unexpected ways.', 280),
                  (258, 6, 'absurdist', 'Absurdist', 'Surreal, illogical or bizarre in style.', 290),
                  (259, 6, 'campy', 'Campy', 'Deliberately or entertainingly over-the-top.', 300),
                  (260, 6, 'arthouse', 'Arthouse', 'Artistic, experimental filmmaking, often from the festival circuit.', 310),
                  (261, 7, 'date_night', 'Date night', 'Works well for a couple to watch together.', 10),
                  (262, 7, 'good_with_friends', 'Good with friends', 'Fun to watch and react to as a group.', 20),
                  (263, 7, 'background_watching', 'Background watching', 'Easy to follow while doing something else.', 30),
                  (264, 7, 'needs_full_attention', 'Needs full attention', 'Complex enough that you need to focus.', 40),
                  (265, 7, 'bingeable', 'Bingeable', 'One continuous story across episodes, with hooks that make you want the next one.', 50),
                  (266, 7, 'christmas_watch', 'Christmas watch', 'Set at or centered on Christmas or the holiday season.', 60),
                  (267, 7, 'halloween_watch', 'Halloween watch', 'Spooky fun suited to Halloween.', 70),
                  (268, 8, 'major_character_dies', 'Major character dies', 'The protagonist, their love interest or another major character dies.', 10),
                  (269, 8, 'villain_wins', 'Villain wins', 'The antagonist succeeds by the end.', 20),
                  (270, 8, 'unreliable_narrator', 'Unreliable narrator', 'The story is told by a narrator whose account turns out to be misleading.', 30),
                  (271, 8, 'twist_ending', 'Twist ending', 'The ending reveals something that changes your understanding of the story.', 40)
                ON CONFLICT (tag_id) DO UPDATE SET tag_category_id = EXCLUDED.tag_category_id, slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;
                """);

            migrationBuilder.Sql("""
                INSERT INTO catalog.format (format_id, slug, label, description, sort_order) VALUES
                  (1, 'live_action', 'Live action', 'Scripted fiction performed by real actors, including puppetry and effects-heavy productions. Use this when no other format applies.', 10),
                  (2, 'animation', 'Animation', 'Animated fiction made with 2D or CGI techniques that is not anime and not stop-motion, such as western cartoons, CGI features and Chinese donghua.', 20),
                  (3, 'anime', 'Anime', 'Animation produced in Japan, or by Japanese anime studios, in the anime tradition.', 30),
                  (4, 'stop_motion', 'Stop-motion', 'Animation made by photographing physical models, clay or puppets frame by frame. Takes precedence over animation and anime.', 40),
                  (5, 'mixed_live_action_animation', 'Live action and animation', 'Real actors and animated characters share the screen as a core feature of the production. Takes precedence over live action and animation.', 50),
                  (6, 'documentary', 'Documentary', 'Non-fiction film or series about real people, events or subjects, including docuseries and animated documentaries. Dramatised biopics with actors are live action, not documentary. Takes precedence over every other format.', 60),
                  (7, 'reality', 'Reality', 'Unscripted TV built around real people in constructed situations: competitions, game shows, dating shows, makeovers and docusoaps.', 70),
                  (8, 'stand_up_special', 'Stand-up special', 'A recorded stand-up comedy performance by one or more comedians.', 80),
                  (9, 'live_performance', 'Live performance recording', 'A recording of a concert, stage play, stage musical, opera, ballet or other live performance.', 90),
                  (10, 'talk_and_variety', 'Talk and variety', 'Talk shows, late-night shows, variety shows, panel shows and news or current-affairs programmes.', 100)
                ON CONFLICT (format_id) DO UPDATE SET slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.audience (audience_id, slug, label, description, sort_order) VALUES
                  (1, 'preschool', 'Preschool', 'Made primarily for children aged about 2 to 6.', 10),
                  (2, 'kids', 'Kids', 'Made primarily for children aged about 6 to 12; adults are not the main target.', 20),
                  (3, 'family', 'Family', 'Made to be enjoyed together by children and adults, with something for both.', 30),
                  (4, 'teen', 'Teen', 'Made primarily for teenagers aged about 13 to 17.', 40),
                  (5, 'adult', 'Adult', 'Made for adults; may contain mature themes or content.', 50)
                ON CONFLICT (audience_id) DO UPDATE SET slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.based_on (based_on_id, slug, label, description, sort_order) VALUES
                  (1, 'original', 'Original', 'An original story not adapted from earlier material. Also used for non-fiction formats (documentary, reality, stand-up, talk) that are not adaptations, and for sequels or spin-offs of original franchises.', 10),
                  (2, 'true_story', 'True story', 'A scripted, dramatised account of real events or real people, including adaptations of memoirs, biographies and journalism. Takes precedence over book.', 20),
                  (3, 'book', 'Book', 'Adapted from fictional prose: novels, novellas, short stories, light novels or web novels.', 30),
                  (4, 'comic', 'Comic', 'Adapted from comics, manga, manhwa, manhua, webtoons or graphic novels.', 40),
                  (5, 'game', 'Game', 'Adapted from a video game, board game, or tabletop or card game.', 50),
                  (6, 'play_or_musical', 'Play or musical', 'Adapted from a stage play, stage musical or opera.', 60),
                  (7, 'folklore_or_myth', 'Folklore or myth', 'Retells traditional material: myths, legends, fairy tales, folk tales, epics or religious texts. Takes precedence over book.', 70),
                  (8, 'remake', 'Remake', 'A new version of an earlier film or series, including reboots and remakes in another country or language. A fresh adaptation of a book counts as book. Sequels, prequels and spin-offs are not remakes: they take the source of their franchise.', 80),
                  (9, 'other', 'Other source', 'Any other source: songs, podcasts, toys, short films expanded into features, or other material.', 90)
                ON CONFLICT (based_on_id) DO UPDATE SET slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.protagonist_age (protagonist_age_id, slug, label, description, sort_order) VALUES
                  (1, 'child', 'Child', 'The main character or characters are children aged 12 or under (or the equivalent life stage for non-human characters).', 10),
                  (2, 'teen', 'Teen', 'The main characters are teenagers aged about 13 to 18, or in secondary school.', 20),
                  (3, 'young_adult', 'Young adult', 'The main characters are out of secondary school and aged about 18 to 29.', 30),
                  (4, 'adult', 'Adult', 'The main characters are aged about 30 to 59.', 40),
                  (5, 'older_adult', 'Older adult', 'The main characters are aged 60 or older.', 50),
                  (6, 'mixed', 'Mixed ages', 'The main characters span two or more of these age groups, with no single dominant group.', 60),
                  (7, 'not_applicable', 'No protagonist', 'No central characters: topic, nature or science documentaries, compilations, talk shows.', 70)
                ON CONFLICT (protagonist_age_id) DO UPDATE SET slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.ending (ending_id, slug, label, description, sort_order) VALUES
                  (1, 'happy', 'Happy', 'The main conflict is resolved and the main characters end clearly better off; earlier losses are not the note the story ends on.', 10),
                  (2, 'bittersweet', 'Bittersweet', 'The main goal is achieved or the conflict resolved, but at a significant cost the story asks you to mourn, such as a death, a separation or a sacrifice.', 20),
                  (3, 'sad', 'Sad', 'Ends in defeat, death, separation or tragedy for the main characters, with no triumph that outweighs it.', 30),
                  (4, 'ambiguous', 'Ambiguous', 'The story is complete, but what really happened or what the ending means is deliberately left to interpretation.', 40),
                  (5, 'open', 'Open', 'Main plot threads are left unresolved: a cliffhanger, an ongoing or cancelled series, or a deliberate stop before resolution. What happened is clear; what comes next is not.', 50),
                  (6, 'not_applicable', 'No story ending', 'Non-narrative titles with no story to end: topic documentaries, stand-up, talk shows, performance recordings.', 60)
                ON CONFLICT (ending_id) DO UPDATE SET slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.time_period (time_period_id, slug, label, description, sort_order) VALUES
                  (1, 'prehistoric', 'Prehistoric', 'Before written history: the Stone Age, cave dwellers, or the age of dinosaurs.', 10),
                  (2, 'ancient', 'Ancient', 'From the first civilisations up to about 500 CE: ancient Egypt, Greece, Rome, China, India and similar.', 20),
                  (3, 'medieval', 'Medieval', 'About 500 to 1499: the Middle Ages and its equivalents worldwide, such as Goryeo, Heian Japan and Tang or Song China.', 30),
                  (4, 'early_modern', '1500s–1700s', 'About 1500 to 1799: Renaissance, Tudor and Elizabethan England, Mughal India, Joseon Korea, Edo Japan, early Qing China, the age of sail.', 40),
                  (5, '1800s', '1800s', '1800 to 1899: Regency, Victorian, Meiji and the American frontier.', 50),
                  (6, '1900s', '1900s', '1900 to 1909, the Edwardian era.', 60),
                  (7, '1910s', '1910s', '1910 to 1919, including the First World War.', 70),
                  (8, '1920s', '1920s', '1920 to 1929.', 80),
                  (9, '1930s', '1930s', '1930 to 1939, including the Great Depression.', 90),
                  (10, '1940s', '1940s', '1940 to 1949, including the Second World War.', 100),
                  (11, '1950s', '1950s', '1950 to 1959.', 110),
                  (12, '1960s', '1960s', '1960 to 1969.', 120),
                  (13, '1970s', '1970s', '1970 to 1979.', 130),
                  (14, '1980s', '1980s', '1980 to 1989.', 140),
                  (15, '1990s', '1990s', '1990 to 1999.', 150),
                  (16, '2000s', '2000s', '2000 to 2009.', 160),
                  (17, '2010s', '2010s', '2010 to 2019.', 170),
                  (18, 'present_day', 'Present day', '2020 or later, in a world like ours today.', 180),
                  (19, 'near_future', 'Near future', 'A recognisable future within roughly a century from now.', 190),
                  (20, 'far_future', 'Far future', 'A distant future far removed from today''s world.', 200),
                  (21, 'timeless_or_secondary_world', 'Timeless or invented world', 'An invented fantasy world with no link to real history, or a setting with no identifiable era.', 210)
                ON CONFLICT (time_period_id) DO UPDATE SET slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.genre (genre_id, slug, label, description, sort_order) VALUES
                  (1, 'action', 'Action', 'Driven by physical conflict: fights, chases, shootouts, stunts and explosions.', 10),
                  (2, 'adventure', 'Adventure', 'Characters set out on an exciting journey or expedition into the unknown.', 20),
                  (3, 'biography', 'Biography', 'Centred on the life, or a defining period, of a real person.', 30),
                  (4, 'comedy', 'Comedy', 'Made primarily to make the audience laugh.', 40),
                  (5, 'crime', 'Crime', 'Centred on criminals, crimes or those who investigate and fight them.', 50),
                  (6, 'drama', 'Drama', 'Serious, character-driven storytelling built on emotional and interpersonal conflict.', 60),
                  (7, 'fantasy', 'Fantasy', 'Features magic, supernatural forces or invented worlds that cannot exist in reality.', 70),
                  (8, 'history', 'History', 'Dramatises or explores real historical periods and events as its central focus.', 80),
                  (9, 'horror', 'Horror', 'Made primarily to frighten, disturb or create dread.', 90),
                  (10, 'martial_arts', 'Martial arts', 'Hand-to-hand fighting skill is central, including kung fu, wuxia, karate and similar traditions.', 100),
                  (11, 'music', 'Music', 'About musicians, bands or making music, where songs are performed as part of the world rather than as musical numbers.', 110),
                  (12, 'musical', 'Musical', 'Characters express the story through song, and often dance, as a core storytelling device.', 120),
                  (13, 'mystery', 'Mystery', 'Driven by a puzzle, crime or secret that the characters and audience try to solve.', 130),
                  (14, 'romance', 'Romance', 'A romantic relationship is a central storyline.', 140),
                  (15, 'sci_fi', 'Sci-fi', 'Built on speculative science or technology: space, futures, aliens, time travel, advanced tech.', 150),
                  (16, 'sports', 'Sports', 'A sport, athletes or a competition in a sport is central to the story.', 160),
                  (17, 'superhero', 'Superhero', 'Costumed or super-powered heroes and villains in the superhero tradition.', 170),
                  (18, 'thriller', 'Thriller', 'Built to create suspense and excitement through danger, threat and high stakes.', 180),
                  (19, 'war', 'War', 'Warfare, soldiers or life during war is central.', 190),
                  (20, 'western', 'Western', 'Set in the American frontier or its equivalents, with cowboys, outlaws and lawmen.', 200)
                ON CONFLICT (genre_id) DO UPDATE SET slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;

                INSERT INTO catalog.tag_category (tag_category_id, slug, label, description, sort_order) VALUES
                  (1, 'story_elements_and_tropes', 'Story elements and tropes', 'Story elements and tropes', 10),
                  (2, 'character_types', 'Character types', 'Character types', 20),
                  (3, 'settings', 'Settings', 'Settings', 30),
                  (4, 'themes', 'Themes', 'Themes', 40),
                  (5, 'emotional_register', 'Emotional register', 'Emotional register', 50),
                  (6, 'structure_and_style', 'Structure and style', 'Structure and style', 60),
                  (7, 'viewing_context', 'Viewing context', 'Viewing context', 70),
                  (8, 'spoilers', 'Spoilers', 'Spoilers', 80)
                ON CONFLICT (tag_category_id) DO UPDATE SET slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;
                """);

            migrationBuilder.Sql("""
                INSERT INTO catalog.content_warning (content_warning_id, slug, label, description, sort_order) VALUES
                  (1, 'sexual_violence', 'Sexual violence', 'Rape, sexual assault or sexual coercion, shown or clearly described.', 10),
                  (2, 'child_abuse', 'Child abuse', 'Physical, sexual or emotional abuse or serious neglect of a child.', 20),
                  (3, 'graphic_violence', 'Graphic violence', 'Violent acts shown explicitly and in detail on screen.', 30),
                  (4, 'animal_harm', 'Animal harm', 'An animal is hurt, killed or dies, including the death of a pet.', 40),
                  (5, 'self_harm_or_suicide', 'Self-harm or suicide', 'Self-harm, suicide or suicide attempts, shown or discussed.', 50),
                  (6, 'drug_use', 'Drug use', 'Characters take illegal or recreational drugs on screen.', 60),
                  (7, 'jump_scares', 'Jump scares', 'Sudden, loud scares designed to startle.', 70),
                  (8, 'strong_language', 'Strong language', 'Frequent swearing or strong profanity.', 80),
                  (9, 'gore', 'Gore', 'Blood, wounds, mutilation or viscera shown in detail.', 90),
                  (10, 'body_horror', 'Body horror', 'Grotesque transformation, mutation or violation of the body.', 100),
                  (11, 'eating_disorders', 'Eating disorders', 'Anorexia, bulimia, binge eating or other disordered eating.', 110),
                  (12, 'pregnancy_loss', 'Pregnancy loss', 'Miscarriage, stillbirth or the loss of a pregnancy.', 120),
                  (13, 'abortion', 'Abortion', 'An abortion is depicted or is a significant plot point.', 130),
                  (14, 'needles', 'Needles', 'Injections, syringes or needles shown on screen.', 140),
                  (15, 'flashing_lights', 'Flashing lights', 'Strobing or rapidly flashing light that may affect photosensitive viewers.', 150),
                  (16, 'domestic_abuse', 'Domestic abuse', 'Physical or emotional abuse between partners or within a household.', 160),
                  (17, 'death_of_a_parent', 'Death of a parent', 'A main character''s parent dies during the story.', 170),
                  (18, 'death_of_a_child', 'Death of a child', 'A child dies during the story.', 180),
                  (19, 'sexual_content', 'Sexual content', 'Explicit or prolonged sex scenes.', 190),
                  (20, 'nudity', 'Nudity', 'Full or partial nudity on screen.', 200),
                  (21, 'alcohol_abuse', 'Alcohol abuse', 'Heavy drinking or alcoholism shown as a problem.', 210),
                  (22, 'torture', 'Torture', 'A character is deliberately tortured on screen.', 220),
                  (23, 'mass_violence_or_terrorism', 'Mass violence or terrorism', 'Mass shootings, bombings or terrorist attacks.', 230),
                  (24, 'kidnapping', 'Kidnapping', 'A character is abducted or held hostage.', 240),
                  (25, 'human_trafficking', 'Human trafficking', 'People are trafficked, sold or held in forced labour or sexual exploitation.', 250),
                  (26, 'terminal_illness', 'Terminal illness', 'A character is dying of an illness such as cancer.', 260),
                  (27, 'racist_abuse', 'Racist abuse', 'Racial slurs, racist violence or racist harassment shown on screen.', 270),
                  (28, 'homophobia_or_transphobia', 'Homophobia or transphobia', 'Homophobic or transphobic slurs, harassment or violence.', 280),
                  (29, 'bullying', 'Bullying', 'Sustained bullying or harassment of a character.', 290),
                  (30, 'infidelity', 'Infidelity', 'A character cheats on a partner or has an affair.', 300),
                  (31, 'incest', 'Incest', 'Sexual or romantic relationships between close relatives.', 310),
                  (32, 'stalking', 'Stalking', 'A character is stalked or obsessively watched.', 320),
                  (33, 'spiders_and_insects', 'Spiders and insects', 'Spiders, insects or swarms shown prominently.', 330),
                  (34, 'drowning', 'Drowning', 'Drowning or near-drowning shown on screen.', 340),
                  (35, 'claustrophobia', 'Claustrophobia', 'Characters trapped in tight, enclosed spaces such as being buried alive.', 350),
                  (36, 'vomiting', 'Vomiting', 'Vomiting shown on screen.', 360)
                ON CONFLICT (content_warning_id) DO UPDATE SET slug = EXCLUDED.slug, label = EXCLUDED.label, description = EXCLUDED.description, sort_order = EXCLUDED.sort_order, is_active = true;
                """);

            migrationBuilder.Sql("""
                INSERT INTO account.user_default_exclusion (user_id, content_warning_id)
                  SELECT user_id, 27 FROM account.user_default_exclusion WHERE content_warning_id = 37
                ON CONFLICT DO NOTHING;
                INSERT INTO catalog.title_content_warning (title_id, content_warning_id)
                  SELECT title_id, 27 FROM catalog.title_content_warning WHERE content_warning_id = 37
                ON CONFLICT DO NOTHING;
                DELETE FROM account.user_default_exclusion WHERE content_warning_id = 37;
                DELETE FROM catalog.title_content_warning WHERE content_warning_id = 37;
                DELETE FROM catalog.content_warning WHERE content_warning_id = 37;
                """);

            migrationBuilder.DropColumn(
                name: "does_not_count",
                schema: "catalog",
                table: "content_warning");
        }
    }
}
