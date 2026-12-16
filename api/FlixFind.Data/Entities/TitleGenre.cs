namespace FlixFind.Data.Entities;

/// <summary>A genre a title has. Central genres are what the title is mainly about; the rest are secondary.</summary>
public sealed class TitleGenre
{
    public long TitleId { get; set; }
    public short GenreId { get; set; }
    public bool IsCentral { get; set; }
}

/// <summary>A tag a title carries. Central tags are core to the plot; the rest are present but incidental.</summary>
public sealed class TitleTag
{
    public long TitleId { get; set; }
    public short TagId { get; set; }
    public bool IsCentral { get; set; }
}

/// <summary>
/// The LLM's verdict on one content warning for a title. A row with IsPresent false means "checked and
/// absent"; no row means the warning was never assessed.
/// </summary>
public sealed class TitleContentWarning
{
    public long TitleId { get; set; }
    public short ContentWarningId { get; set; }
    public bool IsPresent { get; set; }
}
