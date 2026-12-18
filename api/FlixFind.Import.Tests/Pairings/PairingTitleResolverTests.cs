using FlixFind.Data.Entities;
using FlixFind.Import.Pairings;

namespace FlixFind.Import.Tests.Pairings;

public sealed class PairingTitleResolverTests
{
    private static TitleRow Row(long id, string name, int? year, Kind kind = Kind.Movie, string country = "US", string? original = null, bool active = true) =>
        new(id, kind, name, original ?? name, year, [country], active);

    private static PairingTitleResolver Resolver(params TitleRow[] rows) => new(rows);

    [Fact]
    public void Matches_on_name_year_and_kind()
    {
        var match = Resolver(Row(1, "Dark", 2017, Kind.Tv, "DE")).Resolve("Dark", 2017, Kind.Tv);

        Assert.Equal(TitleMatchOutcome.Matched, match.Outcome);
        Assert.Equal(1, match.Title!.TitleId);
    }

    [Theory]
    [InlineData(2016)]
    [InlineData(2018)]
    public void Accepts_a_release_year_one_off(int fileYear)
    {
        var match = Resolver(Row(1, "Paprika", 2017)).Resolve("Paprika", fileYear, Kind.Movie);

        Assert.Equal(TitleMatchOutcome.Matched, match.Outcome);
    }

    [Theory]
    [InlineData(2015)]
    [InlineData(2019)]
    public void Rejects_a_release_year_two_off(int fileYear)
    {
        var match = Resolver(Row(1, "Paprika", 2017)).Resolve("Paprika", fileYear, Kind.Movie);

        Assert.Equal(TitleMatchOutcome.NotFound, match.Outcome);
    }

    [Fact]
    public void A_title_with_no_release_date_never_matches()
    {
        Assert.Equal(TitleMatchOutcome.NotFound, Resolver(Row(1, "Paprika", null)).Resolve("Paprika", 2006, Kind.Movie).Outcome);
    }

    [Fact]
    public void Picks_the_exact_year_over_a_neighbouring_year()
    {
        // Two real titles named Kingdom: the 2019 Korean show and a 2018 one a year away.
        var resolver = Resolver(Row(1, "Kingdom", 2019, Kind.Tv, "KR"), Row(2, "Kingdom", 2018, Kind.Tv, "US"));

        var match = resolver.Resolve("Kingdom", 2019, Kind.Tv);

        Assert.Equal(TitleMatchOutcome.Matched, match.Outcome);
        Assert.Equal(1, match.Title!.TitleId);
    }

    [Fact]
    public void Picks_by_year_when_the_same_name_is_far_apart()
    {
        var resolver = Resolver(Row(1, "Oldboy", 2003, country: "KR"), Row(2, "Oldboy", 2013));

        Assert.Equal(1, resolver.Resolve("Oldboy", 2003, Kind.Movie).Title!.TitleId);
        Assert.Equal(2, resolver.Resolve("Oldboy", 2013, Kind.Movie).Title!.TitleId);
    }

    [Fact]
    public void Two_titles_in_the_same_best_year_are_ambiguous_and_both_listed()
    {
        var resolver = Resolver(Row(1, "The Hunt", 2012, country: "DK"), Row(2, "The Hunt", 2012, country: "US"));

        var match = resolver.Resolve("The Hunt", 2012, Kind.Movie);

        Assert.Equal(TitleMatchOutcome.Ambiguous, match.Outcome);
        Assert.Null(match.Title);
        Assert.Equal([1L, 2L], match.Candidates.Select(t => t.TitleId).Order());
    }

    [Fact]
    public void Two_neighbouring_years_with_no_exact_year_are_ambiguous()
    {
        var resolver = Resolver(Row(1, "The Hunt", 2011), Row(2, "The Hunt", 2013));

        Assert.Equal(TitleMatchOutcome.Ambiguous, resolver.Resolve("The Hunt", 2012, Kind.Movie).Outcome);
    }

    [Fact]
    public void Kind_must_match()
    {
        var resolver = Resolver(Row(1, "Kingdom", 2019, Kind.Tv), Row(2, "Kingdom", 2019, Kind.Movie));

        Assert.Equal(1, resolver.Resolve("Kingdom", 2019, Kind.Tv).Title!.TitleId);
        Assert.Equal(2, resolver.Resolve("Kingdom", 2019, Kind.Movie).Title!.TitleId);
        Assert.Equal(TitleMatchOutcome.NotFound, Resolver(Row(1, "Kingdom", 2019, Kind.Tv)).Resolve("Kingdom", 2019, Kind.Movie).Outcome);
    }

    [Theory]
    [InlineData("amelie")]
    [InlineData("AMELIE")]
    [InlineData("Amélie")]
    [InlineData("  Amélie ")]
    public void Ignores_case_and_accents_in_the_name(string fileName)
    {
        var match = Resolver(Row(1, "Amélie", 2001, country: "FR")).Resolve(fileName, 2001, Kind.Movie);

        Assert.Equal(TitleMatchOutcome.Matched, match.Outcome);
    }

    [Fact]
    public void Accents_in_the_file_match_a_plain_catalog_name()
    {
        Assert.Equal(TitleMatchOutcome.Matched, Resolver(Row(1, "Amelie", 2001)).Resolve("Amélie", 2001, Kind.Movie).Outcome);
    }

    [Fact]
    public void Does_not_fold_anything_else()
    {
        // "Your Name." and "Your Name" are different names: only case and accents are ignored.
        Assert.Equal(TitleMatchOutcome.NotFound, Resolver(Row(1, "Your Name.", 2016)).Resolve("Your Name", 2016, Kind.Movie).Outcome);
    }

    [Fact]
    public void Matches_the_original_title_too()
    {
        var match = Resolver(Row(1, "Money Heist", 2017, Kind.Tv, "ES", original: "La casa de papel")).Resolve("La Casa de Papel", 2017, Kind.Tv);

        Assert.Equal(TitleMatchOutcome.Matched, match.Outcome);
    }

    [Fact]
    public void A_title_whose_display_and_original_names_agree_is_not_counted_twice()
    {
        var match = Resolver(Row(1, "Dark", 2017, Kind.Tv, "DE", original: "DARK")).Resolve("Dark", 2017, Kind.Tv);

        Assert.Equal(TitleMatchOutcome.Matched, match.Outcome);
    }

    [Fact]
    public void Ignores_inactive_titles()
    {
        var resolver = Resolver(Row(1, "Dark", 2017, Kind.Tv, active: false));

        Assert.Equal(TitleMatchOutcome.NotFound, resolver.Resolve("Dark", 2017, Kind.Tv).Outcome);
    }

    [Fact]
    public void Unknown_names_are_not_found()
    {
        Assert.Equal(TitleMatchOutcome.NotFound, Resolver(Row(1, "Dark", 2017)).Resolve("Light", 2017, Kind.Movie).Outcome);
    }

    [Fact]
    public void Country_matches_any_origin_country_in_any_case()
    {
        var title = new TitleRow(1, Kind.Movie, "Pan's Labyrinth", "El laberinto del fauno", 2006, ["MX", "ES"]);

        Assert.True(PairingTitleResolver.HasCountry(title, "ES"));
        Assert.True(PairingTitleResolver.HasCountry(title, "mx"));
        Assert.False(PairingTitleResolver.HasCountry(title, "US"));
    }
}
