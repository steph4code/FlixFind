using FlixFind.Import;

namespace FlixFind.Api.Tests;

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

    [Theory]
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
