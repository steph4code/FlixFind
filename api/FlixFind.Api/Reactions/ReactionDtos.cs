using FlixFind.Data.Entities;

namespace FlixFind.Api.Reactions;

/// <summary>What the signed-in person thinks of one title.</summary>
/// <param name="TitleId">The title's id.</param>
/// <param name="Reaction">One of: liked, okay, disliked, didNotFinish, didNotWatch.</param>
public sealed record ReactionDto(long TitleId, Reaction Reaction);

/// <summary>Everything the signed-in person has reacted to, newest first.</summary>
/// <param name="Reactions">Empty when they have not reacted to anything.</param>
public sealed record MyReactionsDto(ReactionDto[] Reactions);

/// <summary>The person's reaction to a title. Saving replaces any reaction they had to it.</summary>
/// <param name="Reaction">One of: liked, okay, disliked, didNotFinish, didNotWatch.</param>
public sealed record SaveReactionRequest(Reaction Reaction);
