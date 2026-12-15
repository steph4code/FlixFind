using FlixFind.Tests.Shared;
using FlixFind.Import.Imdb;

namespace FlixFind.Import.Tests;

[Collection(PostgresCollection.Name)]
public sealed class StagingLoaderTests(PostgresFixture db)
{
    private const string BasicsHeader = "tconst\ttitleType\tprimaryTitle\toriginalTitle\tisAdult\tstartYear\tendYear\truntimeMinutes\tgenres";

    [Fact]
    public async Task Loads_quotes_backslashes_and_nulls_unchanged()
    {
        var ds = ImportTestSupport.CreateDatasets().Basics;
        var tsv = ImportTestSupport.Tsv(
            BasicsHeader,
            "tt0000001\tmovie\tThe \"Quoted\" Film\tThe \"Quoted\" Film\t0\t1999\t\\N\t120\tDrama,Comedy",
            "tt0000002\ttvSeries\tBack\\slash \\N inside\tBack\\slash\t0\t2001\t2005\t\\N\t\\N");

        var rows = await db.CreateLoader().LoadAsync(ds, ImportTestSupport.Gzip(tsv), CancellationToken.None);

        Assert.Equal(2, rows);
        Assert.Equal("The \"Quoted\" Film",
            await db.ScalarAsync<string>("SELECT primary_title FROM staging.title_basics WHERE tconst = 'tt0000001'"));
        Assert.Equal("Back\\slash \\N inside",
            await db.ScalarAsync<string>("SELECT primary_title FROM staging.title_basics WHERE tconst = 'tt0000002'"));

        // \N alone in a field is NULL; a \N inside a longer value is kept as text.
        Assert.Equal(1L, await db.ScalarAsync<long>("SELECT count(*) FROM staging.title_basics WHERE end_year IS NULL AND tconst = 'tt0000001'"));
        Assert.Equal(1L, await db.ScalarAsync<long>("SELECT count(*) FROM staging.title_basics WHERE runtime_minutes IS NULL AND genres IS NULL AND tconst = 'tt0000002'"));
    }

    [Fact]
    public async Task Loading_twice_does_not_accumulate_rows()
    {
        var ds = ImportTestSupport.CreateDatasets().Ratings;
        var tsv = ImportTestSupport.Tsv("tconst\taverageRating\tnumVotes", "tt0000001\t8.1\t1000", "tt0000002\t5.5\t200");

        await db.CreateLoader().LoadAsync(ds, ImportTestSupport.Gzip(tsv), CancellationToken.None);
        var rows = await db.CreateLoader().LoadAsync(ds, ImportTestSupport.Gzip(tsv), CancellationToken.None);

        Assert.Equal(2, rows);
        Assert.Equal(2L, await db.ScalarAsync<long>("SELECT count(*) FROM staging.title_ratings"));
    }

    [Fact]
    public async Task Malformed_line_error_names_the_file_and_line()
    {
        var ds = ImportTestSupport.CreateDatasets().Basics;
        var tsv = ImportTestSupport.Tsv(
            BasicsHeader,
            "tt0000001\tmovie\tFine\tFine\t0\t1999\t\\N\t120\tDrama",
            "tt0000002\tmovie\tToo few columns");

        var ex = await Assert.ThrowsAsync<StagingLoadException>(() =>
            db.CreateLoader().LoadAsync(ds, ImportTestSupport.Gzip(tsv), CancellationToken.None));

        Assert.Contains("title.basics.tsv.gz", ex.Message);
        Assert.Contains("line 3", ex.Message); // header is line 1
        Assert.IsType<Npgsql.PostgresException>(ex.InnerException);
    }
}
