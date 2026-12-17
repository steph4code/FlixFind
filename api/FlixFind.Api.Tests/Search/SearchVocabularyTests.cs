using FlixFind.Api.Search;

namespace FlixFind.Api.Tests.Search;

public sealed class SearchVocabularyTests
{
    // GB, KR and US with names "GB name" and so on, plus en, es and ko.
    private static readonly SearchVocabulary Vocab = TestSearchVocabulary.Create();

    [Theory]
    [InlineData("KR", "KR")]
    [InlineData("kr", "KR")]
    [InlineData(" gb ", "GB")]
    [InlineData("KR name", "KR")]
    [InlineData("kr NAME", "KR")]
    [InlineData("UK", "GB")]
    [InlineData("USA", "US")]
    [InlineData("America", "US")]
    [InlineData("Korea", "KR")]
    [InlineData("Narnia", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void A_country_is_found_by_code_name_or_common_spelling(string? written, string? expected) =>
        Assert.Equal(expected, Vocab.FindCountry(written));

    [Theory]
    [InlineData("ko", "ko")]
    [InlineData("KO", "ko")]
    [InlineData("ko language", "ko")]
    [InlineData("Klingon", null)]
    [InlineData("  ", null)]
    [InlineData(null, null)]
    public void A_language_is_found_by_code_or_name(string? written, string? expected) =>
        Assert.Equal(expected, Vocab.FindLanguage(written));

    [Fact]
    public void An_alias_for_a_country_that_is_not_in_the_vocabulary_is_ignored()
    {
        var withoutGb = new SearchVocabulary(
            TestSearchVocabulary.Create().Classification,
            [new CountryEntry("KR", "South Korea")], [], [], []);

        Assert.Null(withoutGb.FindCountry("UK"));
        Assert.Equal("KR", withoutGb.FindCountry("south korea"));
    }

    [Fact]
    public void The_mapper_normalizes_and_collapses_what_the_model_wrote()
    {
        var json = FakeSearchIntentClient.Json(
            ("origin_countries", new[] { "South Korea", "kr", "Narnia" }),
            ("exclude_origin_countries", new[] { "UK" }),
            ("original_languages", new[] { "KO language", "ko" }));

        var intent = new SearchIntentMapper(
                Microsoft.Extensions.Logging.Abstractions.NullLogger<SearchIntentMapper>.Instance, TimeProvider.System)
            .Map(json, Vocab, "raw");

        Assert.Equal(["KR"], intent.OriginCountries);
        Assert.Equal(["GB"], intent.ExcludeOriginCountries);
        Assert.Equal(["ko"], intent.OriginalLanguages);
    }
}
