namespace FlixFind.Import.Matching;

public interface ITitleMatcher
{
    Task<MatchResult> MatchAsync(Candidate candidate, CancellationToken ct);
}
