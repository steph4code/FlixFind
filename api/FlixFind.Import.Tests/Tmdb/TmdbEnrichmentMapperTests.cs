using FlixFind.Data.Entities;
using FlixFind.Import.Matching;
using FlixFind.Import.Tmdb;

namespace FlixFind.Import.Tests.Tmdb;

public sealed class TmdbEnrichmentMapperTests
{
    [Fact]
    public void Keeps_directors_writers_creators_and_only_the_top_ten_cast()
    {
        var cast = Enumerable.Range(0, 12)
            .Select(i => new TmdbCastMember(100 + i, $"Actor {i}", "Acting", null, i == 0 ? " Eleven " : "", i))
            .ToList();
        var credits = new TmdbCredits(cast,
        [
            new(1, "Dir One", "Directing", "/d.jpg", "Director"),
            new(2, "Writer Two", "Writing", null, "Screenplay"),
            new(2, "Writer Two", "Writing", null, "Writer"),
            new(3, "Camera Three", "Camera", null, "Director of Photography"),
        ]);

        var mapped = TmdbEnrichmentMapper.Map(credits, [new TmdbCreator(9, "Creator Nine", null)], null);

        Assert.Equal(
            ["creator:Creator Nine", "director:Dir One", "writer:Writer Two"],
            mapped.Credits.Where(c => c.Role != TitleCredit.Roles.Cast).Select(c => $"{c.Role}:{c.Name}"));
        var kept = mapped.Credits.Where(c => c.Role == TitleCredit.Roles.Cast).ToList();
        Assert.Equal(10, kept.Count);
        Assert.Equal("Eleven", kept[0].Character);
        Assert.Null(kept[1].Character);
        Assert.Equal((short)9, kept[^1].BillingOrder);
    }

    [Fact]
    public void Skips_people_without_a_name()
    {
        var mapped = TmdbEnrichmentMapper.Map(new TmdbCredits([new(1, " ", null, null, null, 0)], []), null, null);

        Assert.Empty(mapped.Credits);
    }

    [Fact]
    public void Splits_streaming_from_rent_or_buy_and_ignores_bad_country_codes()
    {
        var providers = new TmdbTitleProviders(new()
        {
            ["us"] = new([new(8)], [new(73)], null, [new(7)], [new(7)]),
            ["USA"] = new([new(8)], null, null, null, null),
        });

        var listings = TmdbEnrichmentMapper.Map(null, null, providers).Providers;

        Assert.Equal(
        [
            new ProviderListing("US", 8, ProviderOffer.Stream),
            new ProviderListing("US", 73, ProviderOffer.Stream),
            new ProviderListing("US", 7, ProviderOffer.RentOrBuy),
        ], listings);
    }

    [Fact]
    public async Task The_matcher_asks_for_credits_and_providers_and_keeps_what_comes_back()
    {
        using var host = new TmdbTestHost(FakeTmdbHandler.Routes(new()
        {
            ["/3/find/tt0000001"] = Samples.Find(tvIds: [66732]),
            ["/3/tv/66732"] = """
                {"id":66732,"name":"Stranger Things","original_name":"Stranger Things","original_language":"en",
                 "first_air_date":"2016-07-15","status":"Ended","origin_country":["US"],
                 "created_by":[{"id":5,"name":"The Duffers","profile_path":null}],
                 "credits":{"cast":[{"id":7,"name":"Millie","known_for_department":"Acting","character":"Eleven","order":0}],"crew":[]},
                 "watch/providers":{"results":{"US":{"flatrate":[{"provider_id":8}]}}}}
                """,
        }));

        var result = await host.Matcher.MatchAsync(Samples.Candidate(), default);

        var matched = Assert.IsType<MatchResult.Matched>(result);
        Assert.Equal(["creator:The Duffers", "cast:Millie"], matched.Details.Enrichment.Credits.Select(c => $"{c.Role}:{c.Name}"));
        Assert.Equal([new ProviderListing("US", 8, ProviderOffer.Stream)], matched.Details.Enrichment.Providers);
        Assert.Contains(host.Handler.Seen, r => r.RequestUri!.Query.Contains("credits,watch/providers"));
    }
}
