-- FlixFind schema reference. The database is changed only through EF Core migrations
-- (api/FlixFind.Data/Migrations); this file mirrors the result for reading.
-- Step 3 will add: title.summary_text, summary_embedding halfvec(384), summary_embedding_model_id,
-- the HNSW index, the vector extension and enrich.embedding_model.

CREATE EXTENSION IF NOT EXISTS pg_trgm;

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
  error_message text,
  files         jsonb,                             -- [{"file":"title.ratings.tsv.gz","etag":"\"...\"","action":"loaded"|"skipped","rows":1737257}, ...]
  CONSTRAINT ck_import_run_status CHECK (status IN ('running','succeeded','failed'))
);
CREATE INDEX ix_import_run_started_at ON catalog.import_run (started_at);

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
  overview          text,                         -- NULL when TMDB has none (never '')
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
  CONSTRAINT ck_origin CHECK (cardinality(origin_countries) >= 1)
);
CREATE INDEX "IX_title_original_language" ON catalog.title (original_language);   -- FK index added by EF
CREATE INDEX ix_title_created_by_run ON catalog.title (created_by_run_id);
CREATE INDEX ix_title_wikidata ON catalog.title (wikidata_id) WHERE wikidata_id IS NOT NULL;
CREATE INDEX ix_title_origin   ON catalog.title USING gin (origin_countries);
CREATE INDEX ix_title_display_trgm  ON catalog.title USING gin (lower(display_title)  gin_trgm_ops);
CREATE INDEX ix_title_original_trgm ON catalog.title USING gin (lower(original_title) gin_trgm_ops);

-- Titles TMDB could not match. Skipped until the retry window passes.
CREATE TABLE catalog.tmdb_match_failure (
  imdb_id      text PRIMARY KEY,
  attempted_at timestamptz NOT NULL,
  error        text
);
CREATE INDEX ix_tmdb_match_failure_attempted_at ON catalog.tmdb_match_failure (attempted_at);

-- Account data. Cognito owns identity (email, name, password); we keep only its `sub`.
-- Rows are created on a person's first authenticated API request.
-- Moods and notes are per-run answers, so they belong to a saved run, not to the person.
CREATE TABLE account."user" (
  user_id              integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  cognito_sub          text NOT NULL,                       -- the Cognito `sub` claim, the same for every sign-in method
  subtitles            text NOT NULL DEFAULT 'any',         -- 'any' | 'english'; default for a run, which can override it
  home_country         char(2),                             -- whose streaming services to show; null until chosen
  preferences_saved_at timestamptz,                         -- null until the person first saves preferences
  created_at           timestamptz NOT NULL DEFAULT now(),
  updated_at           timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT uq_user_cognito_sub UNIQUE (cognito_sub),      -- EF creates this as a unique index
  CONSTRAINT ck_user_subtitles CHECK (subtitles IN ('any','english')),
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
