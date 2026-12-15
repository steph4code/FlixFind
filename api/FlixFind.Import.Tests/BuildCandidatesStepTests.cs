using FlixFind.Tests.Shared;
using FlixFind.Import;
using FlixFind.Import.Imdb;
using FlixFind.Import.Pipeline;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class BuildCandidatesStepTests(PostgresFixture db)
{
    [Fact]
    public async Task Selects_the_right_titles_and_counts_episodes_and_seasons()
    {
        var options = new CatalogImportOptions { MinVotes = 100 };
        var datasets = ImportTestSupport.CreateDatasets();
        var loader = db.CreateLoader();

        var basics = ImportTestSupport.Tsv(
            "tconst\ttitleType\tprimaryTitle\toriginalTitle\tisAdult\tstartYear\tendYear\truntimeMinutes\tgenres",
            "tt01\tmovie\tIn movie\tIn movie\t0\t2000\t\\N\t100\tDrama",
            "tt02\ttvMovie\tIn tv movie\tIn tv movie\t0\t2001\t\\N\t90\tDrama",
            "tt03\ttvSeries\tIn series\tIn series\t0\t2002\t2005\t45\tDrama",
            "tt04\ttvMiniSeries\tIn miniseries\tIn miniseries\t0\t2003\t2003\t50\tDrama",
            "tt05\tmovie\tAdult\tAdult\t1\t2004\t\\N\t80\tAdult",
            "tt06\tmovie\tFew votes\tFew votes\t0\t2005\t\\N\t80\tDrama",
            "tt07\tmovie\tNo rating\tNo rating\t0\t2006\t\\N\t80\tDrama",
            "tt08\ttvEpisode\tAn episode\tAn episode\t0\t2007\t\\N\t30\tDrama",
            "tt09\tshort\tA short\tA short\t0\t2008\t\\N\t10\tDrama",
            "tt10\tmovie\tNull adult flag\tNull adult flag\t\\N\t2009\t\\N\t\\N\t\\N");
        var ratings = ImportTestSupport.Tsv(
            "tconst\taverageRating\tnumVotes",
            "tt01\t7.5\t1000", "tt02\t6.5\t500", "tt03\t8.8\t100000", "tt04\t9.0\t100",
            "tt05\t5.0\t5000", "tt06\t5.0\t99", "tt08\t7.0\t5000", "tt09\t7.0\t5000", "tt10\t4.2\t300");
        // tt03 has 5 episode rows over 2 seasons plus one with no season; tt11 is an episode row for a non-candidate parent.
        var episodes = ImportTestSupport.Tsv(
            "tconst\tparentTconst\tseasonNumber\tepisodeNumber",
            "tt20\ttt03\t1\t1", "tt21\ttt03\t1\t2", "tt22\ttt03\t2\t1", "tt23\ttt03\t2\t2", "tt24\ttt03\t\\N\t\\N",
            "tt25\ttt99\t1\t1");

        await loader.LoadAsync(datasets.Basics, ImportTestSupport.Gzip(basics), default);
        await loader.LoadAsync(datasets.Ratings, ImportTestSupport.Gzip(ratings), default);
        await loader.LoadAsync(datasets.Episode, ImportTestSupport.Gzip(episodes), default);

        var ctx = new ImportContext { RunId = Guid.NewGuid() };
        await new BuildCandidatesStep(db.DataSource, Options.Create(options)).ExecuteAsync(ctx, default);

        var ids = new List<string>();
        await using (var cmd = db.DataSource.CreateCommand("SELECT imdb_id FROM staging.candidate ORDER BY imdb_id"))
        await using (var r = await cmd.ExecuteReaderAsync())
            while (await r.ReadAsync())
                ids.Add(r.GetString(0));

        Assert.Equal(["tt01", "tt02", "tt03", "tt04", "tt10"], ids);
        Assert.Equal(5, ctx.Stats.CandidateTotal);
        Assert.Equal(2, ctx.Stats.CandidatesByType["movie"]);
        Assert.Equal(1, ctx.Stats.CandidatesByType["tvMovie"]);
        Assert.Equal(1, ctx.Stats.CandidatesByType["tvSeries"]);
        Assert.Equal(1, ctx.Stats.CandidatesByType["tvMiniSeries"]);

        // Series: 5 episode rows, 2 distinct non-null seasons. The null-season episode still counts as an episode.
        Assert.Equal(5, await db.ScalarAsync<int>("SELECT episode_count FROM staging.candidate WHERE imdb_id = 'tt03'"));
        Assert.Equal(2, await db.ScalarAsync<int>("SELECT season_count FROM staging.candidate WHERE imdb_id = 'tt03'"));

        // Series with no episode rows: unknown, so NULL. Movies are always NULL.
        Assert.Equal(1L, await db.ScalarAsync<long>(
            "SELECT count(*) FROM staging.candidate WHERE imdb_id = 'tt04' AND episode_count IS NULL AND season_count IS NULL"));
        Assert.Equal(0L, await db.ScalarAsync<long>(
            "SELECT count(*) FROM staging.candidate WHERE title_type IN ('movie','tvMovie') AND (episode_count IS NOT NULL OR season_count IS NOT NULL)"));

        // Typed columns come through.
        Assert.Equal(7.5m, await db.ScalarAsync<decimal>("SELECT imdb_rating FROM staging.candidate WHERE imdb_id = 'tt01'"));
        Assert.Equal(1000, await db.ScalarAsync<int>("SELECT imdb_votes FROM staging.candidate WHERE imdb_id = 'tt01'"));
        Assert.Equal(100, await db.ScalarAsync<int>("SELECT runtime_minutes FROM staging.candidate WHERE imdb_id = 'tt01'"));

        // Running the step again gives the same answer.
        var again = new ImportContext { RunId = Guid.NewGuid() };
        await new BuildCandidatesStep(db.DataSource, Options.Create(options)).ExecuteAsync(again, default);
        Assert.Equal(5, again.Stats.CandidateTotal);
    }
}
