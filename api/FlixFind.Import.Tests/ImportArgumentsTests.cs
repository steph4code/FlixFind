using FlixFind.Import;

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
