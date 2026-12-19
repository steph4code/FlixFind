namespace FlixFind.Import.Matching;

/// <summary>One person's role on a title, as TMDB lists it. <see cref="Role"/> is a <c>TitleCredit.Roles</c> value.</summary>
public sealed record CreditEntry(
    int TmdbPersonId, string Name, string? KnownForDepartment, string? ProfilePath,
    string Role, string? Character, short? BillingOrder);

/// <summary>One streaming provider in one country, and whether it streams the title or rents and sells it.</summary>
public sealed record ProviderListing(string Country, int ProviderId, ProviderOffer Offer);

/// <summary>"Stream" is subscription, free and free-with-ads; "RentOrBuy" is paid per title.</summary>
public enum ProviderOffer
{
    Stream,
    RentOrBuy,
}

/// <summary>What TMDB says about who is in a title and where it streams. Saved with the title.</summary>
public sealed record TitleEnrichment(IReadOnlyList<CreditEntry> Credits, IReadOnlyList<ProviderListing> Providers)
{
    public static TitleEnrichment Empty { get; } = new([], []);
}
