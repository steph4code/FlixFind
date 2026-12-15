using FlixFind.Data.Entities;

namespace FlixFind.Data.Configurations;

/// <summary>
/// The curated services, in display order (tens, so one can be slotted in). Countries start empty:
/// the import fills <c>country_codes</c> and <c>logo_path</c> from TMDB's watch-provider lists.
/// </summary>
internal static class StreamingServiceSeed
{
    public static StreamingService[] All { get; } =
    [
        Make(1, "netflix", "Netflix", AccessModel.Subscription, 8, 1796),
        Make(2, "prime-video", "Prime Video", AccessModel.Subscription, 9, 119),
        Make(3, "disney-plus", "Disney+", AccessModel.Subscription, 337),
        Make(4, "max", "Max", AccessModel.Subscription, 1899, 384),
        Make(5, "hulu", "Hulu", AccessModel.Subscription, 15),
        Make(6, "apple-tv-plus", "Apple TV+", AccessModel.Subscription, 350),
        Make(7, "peacock", "Peacock", AccessModel.FreeWithAds, 386, 387),
        Make(8, "paramount-plus", "Paramount+", AccessModel.Subscription, 531),
        Make(9, "mubi", "Mubi", AccessModel.Subscription, 11),
        Make(10, "rakuten-viki", "Rakuten Viki", AccessModel.FreeOrSubscription, 344),
        Make(11, "crunchyroll", "Crunchyroll", AccessModel.Subscription, 283),
        Make(12, "kanopy", "Kanopy", AccessModel.LibraryCard, 191),
        Make(13, "tubi", "Tubi", AccessModel.FreeWithAds, 73),
        Make(14, "pluto-tv", "Pluto TV", AccessModel.FreeWithAds, 300),
        Make(15, "criterion-channel", "The Criterion Channel", AccessModel.Subscription, 258),
        Make(16, "fandango-at-home", "Fandango at Home", AccessModel.RentOrBuy, 7),
        Make(17, "sundance-now", "Sundance Now", AccessModel.Subscription, 143),
    ];

    // Display order follows the id, in tens.
    private static StreamingService Make(short id, string slug, string name, AccessModel access, params int[] providerIds) => new()
    {
        ServiceId = id,
        Slug = slug,
        Name = name,
        AccessModel = access,
        TmdbProviderIds = providerIds,
        CountryCodes = [],
        SortOrder = (short)(id * 10),
    };
}
