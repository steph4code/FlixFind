using FlixFind.Data.Entities;
using FlixFind.Import.Matching;

namespace FlixFind.Import.Tmdb;

/// <summary>Turns the credits and watch providers TMDB sends with a title into <see cref="TitleEnrichment"/>.</summary>
public static class TmdbEnrichmentMapper
{
    /// <summary>Cast below this billing position are kept; the rest are extras. Matches docs/schema.sql.</summary>
    public const int CastLimit = 10;

    private static readonly string[] WriterJobs = ["Writer", "Screenplay"];

    public static TitleEnrichment Map(
        TmdbCredits? credits, IEnumerable<TmdbCreator>? creators, TmdbTitleProviders? providers) =>
        new(Credits(credits, creators), Providers(providers));

    private static List<CreditEntry> Credits(TmdbCredits? credits, IEnumerable<TmdbCreator>? creators)
    {
        var entries = new List<CreditEntry>();

        foreach (var c in creators ?? [])
            Add(entries, new CreditEntry(c.Id, c.Name ?? "", null, c.ProfilePath, TitleCredit.Roles.Creator, null, null));

        foreach (var c in credits?.Crew ?? [])
        {
            var role = c.Job switch
            {
                "Director" => TitleCredit.Roles.Director,
                _ when c.Job is not null && WriterJobs.Contains(c.Job) => TitleCredit.Roles.Writer,
                _ => null,
            };
            if (role is not null)
                Add(entries, new CreditEntry(c.Id, c.Name ?? "", c.KnownForDepartment, c.ProfilePath, role, null, null));
        }

        foreach (var c in credits?.Cast ?? [])
        {
            if (c.Order is not { } order || order >= CastLimit) continue;
            Add(entries, new CreditEntry(
                c.Id, c.Name ?? "", c.KnownForDepartment, c.ProfilePath, TitleCredit.Roles.Cast,
                string.IsNullOrWhiteSpace(c.Character) ? null : c.Character.Trim(), (short)order));
        }

        return entries;
    }

    /// <summary>Skips people without a name, and a person already listed in the same role (TMDB repeats crew for each job).</summary>
    private static void Add(List<CreditEntry> entries, CreditEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Name)) return;
        if (entries.Any(e => e.TmdbPersonId == entry.TmdbPersonId && e.Role == entry.Role)) return;
        entries.Add(entry with { Name = entry.Name.Trim() });
    }

    private static List<ProviderListing> Providers(TmdbTitleProviders? providers)
    {
        var listings = new List<ProviderListing>();
        foreach (var (country, offers) in providers?.Results ?? [])
        {
            if (country.Length != 2) continue;
            var code = country.ToUpperInvariant();
            foreach (var list in new[] { offers.Flatrate, offers.Free, offers.Ads })
                foreach (var p in list ?? [])
                    listings.Add(new ProviderListing(code, p.ProviderId, ProviderOffer.Stream));
            foreach (var list in new[] { offers.Rent, offers.Buy })
                foreach (var p in list ?? [])
                    listings.Add(new ProviderListing(code, p.ProviderId, ProviderOffer.RentOrBuy));
        }
        return listings.Distinct().ToList();
    }
}
