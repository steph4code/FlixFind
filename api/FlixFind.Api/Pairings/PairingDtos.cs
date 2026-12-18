using FlixFind.Api.Search;
using FlixFind.Api.Titles;

namespace FlixFind.Api.Pairings;

/// <summary>A hand-picked "if you like this, try that" pair, ready to show.</summary>
/// <param name="PairingId">The pair's id.</param>
/// <param name="Reason">One sentence naming the feeling the two titles share.</param>
/// <param name="Liked">The well-known title the person may already love.</param>
/// <param name="Recommended">The title to try next. Its streaming services are those in the person's home country; none when they have no home country.</param>
public sealed record PairingDto(int PairingId, string Reason, TitleSummaryDto Liked, TitleCardDto Recommended);
