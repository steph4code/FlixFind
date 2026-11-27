namespace FlixFind.Import.Imdb;

/// <summary>The three IMDb datasets we stage, defined in one place. Columns are in file order.</summary>
public sealed class ImdbDatasets
{
    public StagingDataset Basics => new(
        "title.basics.tsv.gz",
        "staging.title_basics",
        ["tconst", "title_type", "primary_title", "original_title", "is_adult", "start_year", "end_year", "runtime_minutes", "genres"]);

    public StagingDataset Ratings => new(
        "title.ratings.tsv.gz",
        "staging.title_ratings",
        ["tconst", "average_rating", "num_votes"]);

    public StagingDataset Episode => new(
        "title.episode.tsv.gz",
        "staging.title_episode",
        ["tconst", "parent_tconst", "season_number", "episode_number"]);

    public IReadOnlyList<StagingDataset> All => [Basics, Ratings, Episode];
}
