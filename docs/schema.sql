-- FlixFind schema reference. The database is changed only through EF Core migrations
-- (api/FlixFind.Data/Migrations); this file mirrors the result for reading.

CREATE EXTENSION IF NOT EXISTS pg_trgm;
CREATE EXTENSION IF NOT EXISTS vector;

CREATE TABLE catalog.country (
  code   char(2) PRIMARY KEY,                     -- ISO 3166-1 alpha-2 ('GB', not 'UK')
  name   text NOT NULL,
  region text                                     -- 'Nordics','East Asia'... drives region chips; null until assigned
);

CREATE TABLE catalog.language (                  -- seeded from TMDB /configuration/languages
  code         text PRIMARY KEY,                  -- TMDB code: mostly ISO 639-1, plus a few like 'cn'
  english_name text NOT NULL                      -- 'Korean'
);

-- One row per catalog import run: its settings, outcome, and the IMDb files it used.
CREATE TABLE catalog.import_run (
  run_id        uuid PRIMARY KEY,
  started_at    timestamptz NOT NULL,
  finished_at   timestamptz,                       -- null while running (or if the process was killed)
  status        text NOT NULL,                     -- 'running' | 'succeeded' | 'failed'
  row_limit     integer,                           -- the --limit the run started with; null = none
  min_votes     integer NOT NULL,
  matched       bigint NOT NULL,
  not_found     bigint NOT NULL,
  errors        bigint NOT NULL,
  inserted      bigint NOT NULL,
  updated       bigint NOT NULL,
  classified    bigint NOT NULL DEFAULT 0,         -- titles whose classification this run collected and saved
  classification_failed bigint NOT NULL DEFAULT 0, -- titles whose classification failed when collected
  embedded      bigint NOT NULL DEFAULT 0,         -- titles that got an embedding in this run
  error_message text,
  files         jsonb,                             -- [{"file":"title.ratings.tsv.gz","etag":"\"...\"","action":"loaded"|"skipped","rows":1737257}, ...]
  classification_batches jsonb,                    -- batches this run submitted, collected by a later run: [{"externalId":"msgbatch_...","model":"claude-sonnet-5-5","titleIds":[1,2],"status":"open"|"ended","endedAt":"2026-12-17T01:02:03+00:00"|null}, ...]
  classification_results jsonb,                    -- one per title collected in this run: [{"titleId":1,"status":"succeeded"|"failed","model":"...","error":null,"refusalCategory":null,"missingVocabulary":["..."],"uncertain":["..."]}, ...]
  CONSTRAINT ck_import_run_status CHECK (status IN ('running','succeeded','failed'))
);
CREATE INDEX ix_import_run_started_at ON catalog.import_run (started_at);

-- One row per search, for debugging a surprising result. Nothing in the app reads it. The JSON shapes may change without a migration.
CREATE TABLE catalog.search_run (
  run_id           uuid PRIMARY KEY,
  created_at       timestamptz NOT NULL,
  user_id          integer,                        -- null for a visitor, or after the account is deleted; no email or name is stored
  country          text,                           -- the country whose streaming services were used
  page             integer NOT NULL,
  search_text      text NOT NULL,                  -- the text exactly as it reached the search
  duration_ms      integer NOT NULL,               -- the whole search, the why call included
  intent           jsonb NOT NULL,                 -- what the text was understood to mean (the SearchIntentDto)
  reference_titles jsonb NOT NULL,                 -- the "like X" titles found: [{"titleId":1,"title":"...","year":2010}]
  taste            jsonb,                          -- {"liked":[{"titleId":1,"title":"..."}],"favoriteCount":1,"dislikedCount":0,"didNotFinishCount":0}; null when taste was not used
  results          jsonb NOT NULL,                 -- the page, best first: [{"rank":1,"titleId":1,"title":"...","why":"...","closestLiked":"..."}]
  why_call         jsonb,                          -- the why model call: {"model","effort","inputTokens","outputTokens","durationMs","error"}; null when none was made
  CONSTRAINT fk_search_run_user FOREIGN KEY (user_id) REFERENCES account."user" (user_id) ON DELETE SET NULL
);
CREATE INDEX ix_search_run_created_at ON catalog.search_run (created_at);
CREATE INDEX "IX_search_run_user_id" ON catalog.search_run (user_id);   -- FK index added by EF

CREATE TABLE catalog.title (
  title_id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  kind              text NOT NULL,
  tmdb_id           integer NOT NULL,
  imdb_id           text NOT NULL,                -- import gate: no IMDb ID, not imported
  wikidata_id       text,                         -- optional: without it, no Wikipedia facts
  display_title     text NOT NULL,                -- English title ('Reborn Rich')
  original_title    text NOT NULL,                -- same as display_title for English titles
  original_language text NOT NULL,
  origin_countries  text[] NOT NULL,              -- TMDB order; origin_countries[1] = primary
  overview          text,                         -- NULL when TMDB has none (never ''); shown to users, never replaced
  search_overview   text,                         -- the classifier's overview, written for search; embedded. NULL until classified
  tagline           text,                         -- classifier's spoiler-free hook, under 15 words, shown on cards. NULL until classified
  status            text NOT NULL,
  is_limited_series boolean NOT NULL DEFAULT false,
  release_date      date,                         -- movie release / TV first air date
  last_air_date     date,
  runtime_minutes   integer,                      -- movie runtime, or typical episode length
  season_count      smallint,
  episode_count     integer,
  poster_path       text,                         -- TMDB image path
  backdrop_path     text,
  imdb_rating       numeric(3,1),                 -- NULL until IMDb publishes a rating
  imdb_votes        integer,
  is_active         boolean NOT NULL DEFAULT true,   -- false when TMDB drops it; never hard-delete
  -- Facts the LLM extracts, arrays rather than tables. All embedded; search filters on the four about_* arrays (GIN below).
  story_elements    text[] NOT NULL DEFAULT '{}',
  about_people      text[] NOT NULL DEFAULT '{}',
  about_events      text[] NOT NULL DEFAULT '{}',
  about_places      text[] NOT NULL DEFAULT '{}',
  about_subjects    text[] NOT NULL DEFAULT '{}',
  embedding         halfvec(1024),                  -- of search_overview, subjects, places, people, events; HNSW index below
  embedding_model   text,                           -- 'voyage-4@1024'; set exactly when embedding is
  tmdb_enriched_at  timestamptz,                    -- when the import last saved cast, crew and where it streams from TMDB; NULL until it has
  created_at        timestamptz NOT NULL DEFAULT now(),
  updated_at        timestamptz NOT NULL DEFAULT now(),
  created_by_run_id uuid,                          -- the import run that added it; null for titles from before runs were recorded
  CONSTRAINT fk_title_created_by_run FOREIGN KEY (created_by_run_id) REFERENCES catalog.import_run (run_id),
  CONSTRAINT ck_title_kind CHECK (kind IN ('movie','tv')),
  CONSTRAINT fk_title_original_language FOREIGN KEY (original_language) REFERENCES catalog.language (code),
  CONSTRAINT uq_title_tmdb UNIQUE (kind, tmdb_id),
  CONSTRAINT uq_title_imdb UNIQUE (imdb_id),
  CONSTRAINT ck_status_by_kind CHECK (
    (kind = 'movie' AND status = 'released') OR
    (kind = 'tv'    AND status IN ('ongoing','ended','canceled'))),
  CONSTRAINT ck_tv_cols CHECK (kind = 'tv' OR (NOT is_limited_series AND season_count IS NULL AND episode_count IS NULL)),
  CONSTRAINT ck_origin CHECK (cardinality(origin_countries) >= 1),
  CONSTRAINT ck_title_embedding_model CHECK ((embedding IS NULL) = (embedding_model IS NULL))
);
CREATE INDEX "IX_title_original_language" ON catalog.title (original_language);   -- FK index added by EF
CREATE INDEX ix_title_created_by_run ON catalog.title (created_by_run_id);
CREATE INDEX ix_title_wikidata ON catalog.title (wikidata_id) WHERE wikidata_id IS NOT NULL;
CREATE INDEX ix_title_origin   ON catalog.title USING gin (origin_countries);
CREATE INDEX ix_title_about_people   ON catalog.title USING gin (about_people);
CREATE INDEX ix_title_about_events   ON catalog.title USING gin (about_events);
CREATE INDEX ix_title_about_places   ON catalog.title USING gin (about_places);
CREATE INDEX ix_title_about_subjects ON catalog.title USING gin (about_subjects);
CREATE INDEX ix_title_embedding ON catalog.title USING hnsw (embedding halfvec_cosine_ops);
CREATE INDEX ix_title_display_trgm  ON catalog.title USING gin (lower(display_title)  gin_trgm_ops);
CREATE INDEX ix_title_original_trgm ON catalog.title USING gin (lower(original_title) gin_trgm_ops);

-- Vocabularies the LLM classifies titles with (seeded from docs/flixfind_vocabularies.json; the database is the
-- source of truth after that). Every lookup has the same shape:
CREATE TABLE catalog.format (                   -- what the title is made of: live action, anime, documentary
  format_id           smallint PRIMARY KEY,   -- assigned by hand
  slug       text NOT NULL,             -- the vocabulary id the LLM returns ('sci_fi', '1980s')
  label      text NOT NULL,
  description text NOT NULL,            -- LLM guidance, never sent to clients
  sort_order smallint NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,   -- false retires it; references keep resolving
  CONSTRAINT uq_format_slug UNIQUE (slug)
);
CREATE TABLE catalog.audience (                   -- who it is made for: preschool to adult
  audience_id         smallint PRIMARY KEY,   -- assigned by hand
  slug       text NOT NULL,             -- the vocabulary id the LLM returns ('sci_fi', '1980s')
  label      text NOT NULL,
  description text NOT NULL,            -- LLM guidance, never sent to clients
  sort_order smallint NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,   -- false retires it; references keep resolving
  CONSTRAINT uq_audience_slug UNIQUE (slug)
);
CREATE TABLE catalog.based_on (                   -- what it is adapted from
  based_on_id         smallint PRIMARY KEY,   -- assigned by hand
  slug       text NOT NULL,             -- the vocabulary id the LLM returns ('sci_fi', '1980s')
  label      text NOT NULL,
  description text NOT NULL,            -- LLM guidance, never sent to clients
  sort_order smallint NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,   -- false retires it; references keep resolving
  CONSTRAINT uq_based_on_slug UNIQUE (slug)
);
CREATE TABLE catalog.protagonist_age (                   -- how old the main characters are
  protagonist_age_id  smallint PRIMARY KEY,   -- assigned by hand
  slug       text NOT NULL,             -- the vocabulary id the LLM returns ('sci_fi', '1980s')
  label      text NOT NULL,
  description text NOT NULL,            -- LLM guidance, never sent to clients
  sort_order smallint NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,   -- false retires it; references keep resolving
  CONSTRAINT uq_protagonist_age_slug UNIQUE (slug)
);
CREATE TABLE catalog.ending (                   -- how the story ends
  ending_id           smallint PRIMARY KEY,   -- assigned by hand
  slug       text NOT NULL,             -- the vocabulary id the LLM returns ('sci_fi', '1980s')
  label      text NOT NULL,
  description text NOT NULL,            -- LLM guidance, never sent to clients
  sort_order smallint NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,   -- false retires it; references keep resolving
  CONSTRAINT uq_ending_slug UNIQUE (slug)
);
CREATE TABLE catalog.time_period (                   -- when the story is set; sort_order is chronological
  time_period_id      smallint PRIMARY KEY,   -- assigned by hand
  slug       text NOT NULL,             -- the vocabulary id the LLM returns ('sci_fi', '1980s')
  label      text NOT NULL,
  description text NOT NULL,            -- LLM guidance, never sent to clients
  sort_order smallint NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,   -- false retires it; references keep resolving
  CONSTRAINT uq_time_period_slug UNIQUE (slug)
);
CREATE TABLE catalog.genre (                   -- several per title, see title_genre
  genre_id            smallint PRIMARY KEY,   -- assigned by hand
  slug       text NOT NULL,             -- the vocabulary id the LLM returns ('sci_fi', '1980s')
  label      text NOT NULL,
  description text NOT NULL,            -- LLM guidance, never sent to clients
  sort_order smallint NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,   -- false retires it; references keep resolving
  CONSTRAINT uq_genre_slug UNIQUE (slug)
);
CREATE TABLE catalog.content_warning (                   -- several per title, see title_content_warning
  content_warning_id  smallint PRIMARY KEY,   -- assigned by hand
  slug       text NOT NULL,             -- the vocabulary id the LLM returns ('sci_fi', '1980s')
  label      text NOT NULL,
  description text NOT NULL,            -- LLM guidance, never sent to clients
  does_not_count text,                  -- what does not count as this warning; LLM guidance, never sent to clients
  sort_order smallint NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,   -- false retires it; references keep resolving
  CONSTRAINT uq_content_warning_slug UNIQUE (slug)
);
CREATE TABLE catalog.tag_category (                   -- groups tags: themes, settings, emotional register...
  tag_category_id     smallint PRIMARY KEY,   -- assigned by hand
  slug       text NOT NULL,             -- the vocabulary id the LLM returns ('sci_fi', '1980s')
  label      text NOT NULL,
  description text NOT NULL,            -- LLM guidance, never sent to clients
  sort_order smallint NOT NULL DEFAULT 0,
  is_active  boolean NOT NULL DEFAULT true,   -- false retires it; references keep resolving
  CONSTRAINT uq_tag_category_slug UNIQUE (slug)
);

-- Tags. tag_category replaces the old tag_type enum.
CREATE TABLE catalog.tag (
  tag_id          smallint PRIMARY KEY,         -- assigned by hand
  tag_category_id smallint NOT NULL,
  slug            text NOT NULL,
  label           text NOT NULL,
  description     text NOT NULL,
  sort_order      smallint NOT NULL DEFAULT 0,
  is_active       boolean NOT NULL DEFAULT true,
  CONSTRAINT uq_tag_slug UNIQUE (slug),
  CONSTRAINT fk_tag_tag_category FOREIGN KEY (tag_category_id) REFERENCES catalog.tag_category (tag_category_id)
);
CREATE INDEX ix_tag_category_sort ON catalog.tag (tag_category_id, sort_order);

-- title also has (all nullable smallint, null = not classified yet; each FK restricts and is indexed):
--   format_id, audience_id, based_on_id, protagonist_age_id, ending_id, time_period_id

CREATE TABLE catalog.title_genre (
  title_id   bigint   NOT NULL,
  genre_id   smallint NOT NULL,
  is_central boolean  NOT NULL DEFAULT false,    -- the title is mainly this genre
  CONSTRAINT pk_title_genre PRIMARY KEY (title_id, genre_id),
  CONSTRAINT fk_title_genre_title FOREIGN KEY (title_id) REFERENCES catalog.title (title_id) ON DELETE CASCADE,
  CONSTRAINT fk_title_genre_genre FOREIGN KEY (genre_id) REFERENCES catalog.genre (genre_id)
);
CREATE INDEX ix_title_genre_genre ON catalog.title_genre (genre_id);

CREATE TABLE catalog.title_tag (
  title_id   bigint   NOT NULL,
  tag_id     smallint NOT NULL,
  is_central boolean  NOT NULL DEFAULT false,    -- core to the plot, not incidental
  CONSTRAINT pk_title_tag PRIMARY KEY (title_id, tag_id),
  CONSTRAINT fk_title_tag_title FOREIGN KEY (title_id) REFERENCES catalog.title (title_id) ON DELETE CASCADE,
  CONSTRAINT fk_title_tag_tag   FOREIGN KEY (tag_id)   REFERENCES catalog.tag (tag_id)
);
CREATE INDEX ix_title_tag_tag ON catalog.title_tag (tag_id);

-- A row means the title has the warning; no row means it does not.
CREATE TABLE catalog.title_content_warning (
  title_id           bigint   NOT NULL,
  content_warning_id smallint NOT NULL,
  CONSTRAINT pk_title_content_warning PRIMARY KEY (title_id, content_warning_id),
  CONSTRAINT fk_title_content_warning_title   FOREIGN KEY (title_id) REFERENCES catalog.title (title_id) ON DELETE CASCADE,
  CONSTRAINT fk_title_content_warning_warning FOREIGN KEY (content_warning_id) REFERENCES catalog.content_warning (content_warning_id)
);
CREATE INDEX ix_title_content_warning_warning ON catalog.title_content_warning (content_warning_id);

-- People credited on titles, from TMDB.
CREATE TABLE catalog.person (
  person_id            bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  tmdb_person_id       integer NOT NULL,
  name                 text NOT NULL,
  known_for_department text,
  profile_path         text,                       -- TMDB headshot path
  CONSTRAINT uq_person_tmdb UNIQUE (tmdb_person_id)   -- EF creates this as a unique index
);

CREATE TABLE catalog.title_credit (
  title_id      bigint   NOT NULL,
  person_id     bigint   NOT NULL,
  role          text     NOT NULL,
  character     text,
  billing_order smallint,                           -- cast: keep billing_order < 10
  CONSTRAINT pk_title_credit PRIMARY KEY (title_id, person_id, role),
  CONSTRAINT ck_title_credit_role CHECK (role IN ('director','creator','writer','cast')),
  CONSTRAINT fk_title_credit_title  FOREIGN KEY (title_id)  REFERENCES catalog.title (title_id) ON DELETE CASCADE,
  CONSTRAINT fk_title_credit_person FOREIGN KEY (person_id) REFERENCES catalog.person (person_id)
);
CREATE INDEX ix_credit_person ON catalog.title_credit (person_id);

-- A rating one country publishes and the minimum age it means. Seeded by a migration; the import's
-- age-rating step adds any rating TMDB lists that is missing (min_age from the text if it is a number, else null).
CREATE TABLE catalog.age_rating (
  age_rating_id integer GENERATED BY DEFAULT AS IDENTITY,
  country       char(2) NOT NULL,
  rating        text    NOT NULL,                      -- as TMDB publishes it: 'TV-MA', '15'
  min_age       smallint,                              -- null when the rating carries no age ('NR') or isn't decided yet
  CONSTRAINT pk_age_rating PRIMARY KEY (age_rating_id),
  CONSTRAINT fk_age_rating_country FOREIGN KEY (country) REFERENCES catalog.country (code) ON DELETE CASCADE
);
CREATE UNIQUE INDEX ux_age_rating_country_rating ON catalog.age_rating (country, rating);

-- Which age ratings a title carries (at most one per country in practice).
CREATE TABLE catalog.title_age_rating (
  title_id      bigint  NOT NULL,
  age_rating_id integer NOT NULL,
  CONSTRAINT pk_title_age_rating PRIMARY KEY (title_id, age_rating_id),
  CONSTRAINT fk_title_age_rating_title      FOREIGN KEY (title_id)      REFERENCES catalog.title (title_id) ON DELETE CASCADE,
  CONSTRAINT fk_title_age_rating_age_rating FOREIGN KEY (age_rating_id) REFERENCES catalog.age_rating (age_rating_id)
);
CREATE INDEX ix_title_age_rating_rating_title ON catalog.title_age_rating (age_rating_id, title_id);

-- Titles TMDB could not match. Skipped until the retry window passes.
CREATE TABLE catalog.tmdb_match_failure (
  imdb_id      text PRIMARY KEY,
  attempted_at timestamptz NOT NULL,
  error        text
);
CREATE INDEX ix_tmdb_match_failure_attempted_at ON catalog.tmdb_match_failure (attempted_at);

-- Hand-picked "if you liked this, try that" pairs. Loaded from api/FlixFind.Import/Data/curated-pairings.json by the
-- import's pairings step, which finds titles by name, year and kind. Rows are never deleted: is_active goes false
-- when a pair leaves the file or one of its titles leaves the catalog.
CREATE TABLE catalog.curated_pairing (
  pairing_id           int GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  liked_title_id       bigint NOT NULL,                -- the popular title people already love
  recommended_title_id bigint NOT NULL,                -- the title we suggest next, from another country
  reason               text NOT NULL,                  -- one sentence naming the shared feeling
  is_active            boolean NOT NULL DEFAULT true,
  CONSTRAINT fk_curated_pairing_liked_title       FOREIGN KEY (liked_title_id)       REFERENCES catalog.title (title_id) ON DELETE CASCADE,
  CONSTRAINT fk_curated_pairing_recommended_title FOREIGN KEY (recommended_title_id) REFERENCES catalog.title (title_id) ON DELETE CASCADE,
  CONSTRAINT ck_curated_pairing_distinct CHECK (liked_title_id <> recommended_title_id)
);
CREATE UNIQUE INDEX uq_curated_pairing ON catalog.curated_pairing (liked_title_id, recommended_title_id);
CREATE INDEX ix_curated_pairing_recommended_title ON catalog.curated_pairing (recommended_title_id);   -- FK index

-- Account data. Cognito owns identity (email, name, password); we keep only its `sub`.
-- Rows are created on a person's first authenticated API request.
-- Moods, notes, kind, who is watching and minimum episodes are per-run answers, so they belong to a saved run,
-- not to the person. The quality bar and content warnings to leave out are standing defaults a run can adjust.
CREATE TABLE account."user" (
  user_id              integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  cognito_sub          text NOT NULL,                       -- the Cognito `sub` claim, the same for every sign-in method
  subtitles            text NOT NULL DEFAULT 'any',         -- 'any' | 'english'; default for a run, which can override it
  home_country         char(2),                             -- whose streaming services to show; null until chosen
  default_min_rating   smallint,                            -- default lowest IMDb rating (one of the offered ratings); null = no limit
  default_min_votes    integer,                             -- default fewest IMDb votes (one of the offered counts); null = no limit
  include_seen         boolean NOT NULL DEFAULT false,      -- recommend titles the person already rated
  include_watchlist    boolean NOT NULL DEFAULT true,       -- recommend titles on their watchlist
  include_surprises    boolean NOT NULL DEFAULT true,       -- mix a few picks outside their usual taste into page 1
  preferences_saved_at timestamptz,                         -- null until the person first saves preferences
  created_at           timestamptz NOT NULL DEFAULT now(),
  updated_at           timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT uq_user_cognito_sub UNIQUE (cognito_sub),      -- EF creates this as a unique index
  CONSTRAINT ck_user_subtitles CHECK (subtitles IN ('any','english')),
  CONSTRAINT ck_user_default_min_rating CHECK (default_min_rating BETWEEN 1 AND 10),
  CONSTRAINT ck_user_default_min_votes CHECK (default_min_votes > 0),
  CONSTRAINT fk_user_home_country FOREIGN KEY (home_country) REFERENCES catalog.country (code)
);
CREATE INDEX ix_user_home_country ON account."user" (home_country);

-- Streaming services people pick as "where I watch". Populated by hand (the migration seeds the starter set);
-- the import's availability step fills country_codes and logo_path from TMDB's watch-provider lists.
CREATE TABLE avail.streaming_service (
  service_id        smallint PRIMARY KEY,           -- assigned by hand
  slug              text NOT NULL,                  -- 'prime-video'; key translations and saved choices on this
  name              text NOT NULL,
  access_model      text NOT NULL,                  -- 'subscription' | 'free_with_ads' | 'free_or_subscription' | 'library_card' | 'rent_or_buy'
  logo_path         text,                           -- TMDB image path
  tmdb_provider_ids integer[] NOT NULL,             -- every TMDB provider id that counts as this service
  country_codes     text[] NOT NULL DEFAULT '{}',   -- ISO 3166-1 alpha-2 codes where it streams; no index, the table is tiny
  sort_order        smallint NOT NULL,              -- display order, lowest first, numbered in tens
  CONSTRAINT uq_streaming_service_slug UNIQUE (slug),   -- EF creates this as a unique index
  CONSTRAINT ck_streaming_service_access_model CHECK (
    access_model IN ('subscription','free_with_ads','free_or_subscription','library_card','rent_or_buy'))
);

-- Streaming services the person subscribes to.
CREATE TABLE account.user_service (
  user_id    integer  NOT NULL,
  service_id smallint NOT NULL,
  CONSTRAINT pk_user_service PRIMARY KEY (user_id, service_id),
  CONSTRAINT fk_user_service_user    FOREIGN KEY (user_id)    REFERENCES account."user" (user_id) ON DELETE CASCADE,
  CONSTRAINT fk_user_service_service FOREIGN KEY (service_id) REFERENCES avail.streaming_service (service_id)
);
CREATE INDEX ix_user_service_service ON account.user_service (service_id);   -- alert fan-out

-- Content warnings the person leaves out by default. A run starts from these and can adjust them.
-- Sensitive: never log or send to monitoring. Warnings retire (is_active = false), they are not deleted
-- (except once, in the SyncVocabulary migration, which moved the choices it could to the new warnings first).
CREATE TABLE account.user_default_exclusion (
  user_id            integer  NOT NULL,
  content_warning_id smallint NOT NULL,
  CONSTRAINT pk_user_default_exclusion PRIMARY KEY (user_id, content_warning_id),
  CONSTRAINT fk_user_default_exclusion_user    FOREIGN KEY (user_id) REFERENCES account."user" (user_id) ON DELETE CASCADE,
  CONSTRAINT fk_user_default_exclusion_warning FOREIGN KEY (content_warning_id) REFERENCES catalog.content_warning (content_warning_id)
);
CREATE INDEX ix_user_default_exclusion_warning ON account.user_default_exclusion (content_warning_id);

-- What a person thinks of a title: one row per person and title, replaced as a whole on each save. A row says a rating,
-- that they did not finish it, or both; "haven't seen it" is no row. Search uses it: rated titles are left out of
-- results, liked titles pull similar ones up (favorites most of all), disliked and did-not-finish-only titles push
-- similar ones down. did-not-finish-only titles still show up.
CREATE TABLE account.user_title_reaction (
  user_id        integer     NOT NULL,
  title_id       bigint      NOT NULL,
  rating         text,                                       -- 'liked' | 'okay' | 'disliked'; NULL when they only did not finish it
  did_not_finish boolean     NOT NULL DEFAULT false,         -- started it and stopped; can go with a rating
  is_favorite    boolean     NOT NULL DEFAULT false,         -- one of a few titles they love most; at most Reactions:MaxFavorites per person (enforced by the API)
  created_at     timestamptz NOT NULL DEFAULT now(),
  updated_at     timestamptz NOT NULL DEFAULT now(),         -- when the reaction last changed; newest reactions shape taste first
  CONSTRAINT pk_user_title_reaction PRIMARY KEY (user_id, title_id),
  CONSTRAINT ck_user_title_reaction_rating CHECK (rating IN ('liked','okay','disliked')),
  CONSTRAINT ck_user_title_reaction_says_something CHECK (rating IS NOT NULL OR did_not_finish),
  CONSTRAINT ck_user_title_reaction_favorite_liked CHECK (NOT is_favorite OR rating = 'liked'),
  CONSTRAINT fk_user_title_reaction_user  FOREIGN KEY (user_id)  REFERENCES account."user" (user_id) ON DELETE CASCADE,
  CONSTRAINT fk_user_title_reaction_title FOREIGN KEY (title_id) REFERENCES catalog.title (title_id) ON DELETE CASCADE
);
CREATE INDEX ix_user_title_reaction_title ON account.user_title_reaction (title_id);
CREATE INDEX ix_user_title_reaction_favorite ON account.user_title_reaction (user_id) WHERE is_favorite;

-- Titles a person saved to watch later. At most one row per person and title; the watchlist lists newest first.
-- Removing a title soft-deletes the row (is_deleted), so the list only shows rows where is_deleted is false.
CREATE TABLE account.watchlist_item (
  user_id    integer     NOT NULL,
  title_id   bigint      NOT NULL,
  added_at   timestamptz NOT NULL DEFAULT now(),
  is_deleted boolean     NOT NULL DEFAULT false,
  deleted_at timestamptz,                           -- when it was removed; null while on the list
  source     varchar(100),   -- where the save came from, a short code the client translates: liked:<titleId>, mood:<slug>, country:<code>, picks (max 100 chars)
  CONSTRAINT pk_watchlist_item PRIMARY KEY (user_id, title_id),
  CONSTRAINT fk_watchlist_item_user  FOREIGN KEY (user_id)  REFERENCES account."user" (user_id) ON DELETE CASCADE,
  CONSTRAINT fk_watchlist_item_title FOREIGN KEY (title_id) REFERENCES catalog.title (title_id) ON DELETE CASCADE
);
CREATE INDEX ix_watchlist_item_title ON account.watchlist_item (title_id);
CREATE INDEX ix_watchlist_item_user_added ON account.watchlist_item (user_id, added_at DESC) WHERE NOT is_deleted;

-- Which streaming service carries a title in a country.
CREATE TABLE avail.title_provider (
  title_id   bigint   NOT NULL,
  country    char(2)  NOT NULL,
  service_id smallint NOT NULL,
  first_seen date     NOT NULL,                     -- the first day an import saw it available
  CONSTRAINT pk_title_provider PRIMARY KEY (title_id, country, service_id),
  CONSTRAINT fk_title_provider_title   FOREIGN KEY (title_id)   REFERENCES catalog.title (title_id) ON DELETE CASCADE,
  CONSTRAINT fk_title_provider_country FOREIGN KEY (country)    REFERENCES catalog.country (code),
  CONSTRAINT fk_title_provider_service FOREIGN KEY (service_id) REFERENCES avail.streaming_service (service_id)
);
CREATE INDEX ix_title_provider_country_service ON avail.title_provider (country, service_id);
