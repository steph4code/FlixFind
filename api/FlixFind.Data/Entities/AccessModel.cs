namespace FlixFind.Data.Entities;

/// <summary>How a person gets to watch on a streaming service. Clients translate it into the tile subtitle.</summary>
public enum AccessModel
{
    Subscription,
    FreeWithAds,

    /// <summary>Free with ads, or a paid plan without them (for example Rakuten Viki).</summary>
    FreeOrSubscription,

    /// <summary>Free with a library card (for example Kanopy).</summary>
    LibraryCard,
    RentOrBuy,
}

/// <summary>Maps <see cref="AccessModel"/> to the snake_case text stored in avail.streaming_service.access_model.</summary>
public static class AccessModelColumn
{
    public static string ToDb(this AccessModel model) => model switch
    {
        AccessModel.Subscription => "subscription",
        AccessModel.FreeWithAds => "free_with_ads",
        AccessModel.FreeOrSubscription => "free_or_subscription",
        AccessModel.LibraryCard => "library_card",
        AccessModel.RentOrBuy => "rent_or_buy",
        _ => throw new ArgumentOutOfRangeException(nameof(model), model, "Unmapped access model."),
    };

    public static AccessModel FromDb(string value)
    {
        foreach (var model in Enum.GetValues<AccessModel>())
            if (model.ToDb() == value) return model;
        throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown access_model in database.");
    }

    /// <summary>The SQL list for the CHECK constraint, built from the enum so the two cannot drift.</summary>
    public static string CheckList() => string.Join(",", Enum.GetValues<AccessModel>().Select(m => $"'{m.ToDb()}'"));
}
