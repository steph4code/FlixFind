using FlixFind.Api.Search;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FlixFind.Api.Tests.Search;

public sealed class SearchIntentParserTests
{
    private const string KoreanThriller = """{"origin_countries":["KR"],"include_genres":["thriller"]}""";

    private readonly FakeClient _client = new();
    private readonly SearchOptions _options = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    private SearchIntentParser NewParser() => new(
        new FakeProvider(TestSearchVocabulary.Create()),
        _client,
        new SearchIntentMapper(NullLogger<SearchIntentMapper>.Instance, TimeProvider.System),
        _cache,
        Options.Create(_options),
        NullLogger<SearchIntentParser>.Instance);

    [Fact]
    public async Task The_answer_is_mapped_against_the_vocabulary()
    {
        _client.Reply = SearchIntentReply.Success(KoreanThriller);

        var intent = await NewParser().ParseAsync("Korean thrillers", default);

        Assert.Equal(["KR"], intent.OriginCountries);
        Assert.Single(intent.IncludeGenreIds);
        Assert.False(intent.IsFallback);
    }

    [Fact]
    public async Task The_same_text_in_another_case_or_spacing_is_answered_from_the_cache()
    {
        _client.Reply = SearchIntentReply.Success(KoreanThriller);
        var parser = NewParser();

        await parser.ParseAsync("Korean thrillers", default);
        var again = await parser.ParseAsync("  korean   THRILLERS ", default);

        Assert.Equal(1, _client.Calls);
        Assert.Equal(["KR"], again.OriginCountries);
    }

    [Fact]
    public async Task A_failed_call_gives_a_plain_text_intent_that_is_not_cached()
    {
        _client.Reply = SearchIntentReply.Failure("timed out");
        var parser = NewParser();

        var failed = await parser.ParseAsync("Korean thrillers", default);
        _client.Reply = SearchIntentReply.Success(KoreanThriller);
        var recovered = await parser.ParseAsync("Korean thrillers", default);

        Assert.True(failed.IsFallback);
        Assert.Equal("Korean thrillers", failed.SearchText);
        Assert.False(recovered.IsFallback);
        Assert.Equal(2, _client.Calls);
    }

    [Fact]
    public async Task Bad_json_gives_a_plain_text_intent_that_is_not_cached()
    {
        _client.Reply = SearchIntentReply.Success("nope");
        var parser = NewParser();

        var first = await parser.ParseAsync("dark", default);
        await parser.ParseAsync("dark", default);

        Assert.True(first.IsFallback);
        Assert.Equal(2, _client.Calls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \t\n")]
    public async Task Empty_text_makes_no_call(string? text)
    {
        var intent = await NewParser().ParseAsync(text, default);

        Assert.Equal(0, _client.Calls);
        Assert.Null(intent.SearchText);
    }

    [Fact]
    public async Task Long_text_is_cut_before_it_is_sent()
    {
        _client.Reply = SearchIntentReply.Success("{}");

        await NewParser().ParseAsync(new string('a', 5000), default);

        Assert.Equal(_options.MaxQueryLength, _client.LastText!.Length);
    }

    [Fact]
    public void Normalize_collapses_whitespace_and_trims()
    {
        Assert.Equal("a b c", SearchIntentParser.Normalize("  a \t b\n\nc  ", 100));
        Assert.Equal("abc", SearchIntentParser.Normalize("abcdef", 3));
        Assert.Equal("", SearchIntentParser.Normalize(null, 100));
    }

    private sealed class FakeProvider(SearchVocabulary vocabulary) : ISearchVocabularyProvider
    {
        public Task<SearchVocabulary> GetAsync(CancellationToken ct) => Task.FromResult(vocabulary);
    }

    private sealed class FakeClient : ISearchIntentClient
    {
        public SearchIntentReply Reply { get; set; } = SearchIntentReply.Success("{}");
        public int Calls { get; private set; }
        public string? LastText { get; private set; }

        public Task<SearchIntentReply> ParseAsync(SearchIntentPrompt prompt, string userText, CancellationToken ct)
        {
            Calls++;
            LastText = userText;
            return Task.FromResult(Reply);
        }
    }
}
