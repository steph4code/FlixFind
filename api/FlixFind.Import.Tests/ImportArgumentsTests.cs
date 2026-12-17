using FlixFind.Import;
using FlixFind.Import.Pipeline;

namespace FlixFind.Import.Tests;

public sealed class ImportArgumentsTests
{
    [Fact]
    public void No_arguments_are_valid_with_no_limit()
    {
        Assert.True(ImportArguments.IsValid([]));
        Assert.Null(ImportArguments.ReadLimit([]));
    }

    [Fact]
    public void Limit_with_a_positive_number_is_valid_and_read()
    {
        string[] args = ["--limit", "5"];
        Assert.True(ImportArguments.IsValid(args));
        Assert.Equal(5, ImportArguments.ReadLimit(args));
    }

    [Fact]
    public void Force_download_is_valid_alone_or_with_a_limit_in_either_order()
    {
        foreach (var args in new[] { new[] { "--force-download" }, ["--limit", "5", "--force-download"], ["--force-download", "--limit", "5"] })
        {
            Assert.True(ImportArguments.IsValid(args));
            Assert.True(ImportArguments.ReadForceDownload(args));
        }

        Assert.Equal(5, ImportArguments.ReadLimit(["--force-download", "--limit", "5"]));
        Assert.False(ImportArguments.ReadForceDownload(["--limit", "5"]));
    }

    [Fact]
    public void No_arguments_skip_nothing()
    {
        Assert.Empty(ImportArguments.ReadSkipped([]));
    }

    [Theory]
    [InlineData("--skip-imdb", ImportGroup.Imdb)]
    [InlineData("--skip-tmdb", ImportGroup.Tmdb)]
    [InlineData("--skip-classification", ImportGroup.Classification)]
    [InlineData("--skip-embedding", ImportGroup.Embedding)]
    public void Each_skip_flag_is_valid_alone_and_skips_its_group(string flag, ImportGroup group)
    {
        Assert.True(ImportArguments.IsValid([flag]));
        Assert.Equal([group], ImportArguments.ReadSkipped([flag]));
    }

    [Fact]
    public void Skip_flags_mix_with_the_other_flags_in_any_order()
    {
        string[] args = ["--skip-imdb", "--limit", "5", "--skip-tmdb", "--force-download", "--skip-classification"];

        Assert.True(ImportArguments.IsValid(args));
        Assert.Equal(5, ImportArguments.ReadLimit(args));
        Assert.True(ImportArguments.ReadForceDownload(args));
        Assert.Equal(new HashSet<ImportGroup> { ImportGroup.Imdb, ImportGroup.Tmdb, ImportGroup.Classification }, ImportArguments.ReadSkipped(args));
    }

    [Theory]
    [InlineData("--skip-imdb", "--skip-imdb")]
    [InlineData("--skip-embedding", "--limit", "5", "--skip-embedding")]
    [InlineData("--skip-everything")]
    [InlineData("--skip-")]
    [InlineData("--skip-Imdb")]
    public void Repeated_or_unknown_skip_flags_are_invalid(params string[] args)
    {
        Assert.False(ImportArguments.IsValid(args));
        Assert.Empty(ImportArguments.ReadSkipped(args));
    }

    [Theory]
    [InlineData("--force-download", "--force-download")]
    [InlineData("--limit", "5", "--limit", "6")]
    [InlineData("--force-download", "--limit")]
    [InlineData("--limit", "0")]
    [InlineData("--limit", "-1")]
    [InlineData("--limit", "abc")]
    [InlineData("--limit")]
    [InlineData("import-catalog")]
    [InlineData("--limit", "5", "extra")]
    public void Anything_else_is_invalid(params string[] args)
    {
        Assert.False(ImportArguments.IsValid(args));
    }
}
