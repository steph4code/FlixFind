namespace FlixFind.Import.Matching;

/// <summary>Outcome of trying to match one candidate on TMDB.</summary>
public abstract record MatchResult
{
    private MatchResult() { }

    /// <param name="CrossList">True when TMDB lists the title as the other kind than IMDb's type suggests.</param>
    public sealed record Matched(TitleDetails Details, bool CrossList) : MatchResult;

    /// <summary>A definitive miss: retrying soon won't change it.</summary>
    public sealed record NotFound(string Reason) : MatchResult;

    /// <summary>A transient failure (network, 5xx after retries). Worth trying again on the next run.</summary>
    public sealed record Failed(string Error) : MatchResult;
}
