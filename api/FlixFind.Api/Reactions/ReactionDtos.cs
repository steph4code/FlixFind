using FlixFind.Data.Entities;

namespace FlixFind.Api.Reactions;

/// <summary>What the signed-in person thinks of one title.</summary>
/// <param name="TitleId">The title's id.</param>
/// <param name="Rating">liked, okay or disliked; null when they only said they did not finish it.</param>
/// <param name="DidNotFinish">True when they started it and stopped. Can go with a rating.</param>
/// <param name="IsFavorite">True for one of the few titles they love most. Always a liked title.</param>
public sealed record ReactionDto(long TitleId, Rating? Rating, bool DidNotFinish, bool IsFavorite);

/// <summary>Everything the signed-in person has reacted to, newest first.</summary>
/// <param name="Reactions">Empty when they have not reacted to anything.</param>
public sealed record MyReactionsDto(ReactionDto[] Reactions);

/// <summary>The person's reaction to a title. Saving replaces whatever they had, so send the whole picture.</summary>
/// <param name="Rating">liked, okay or disliked, or null for none.</param>
/// <param name="DidNotFinish">True when they started it and stopped.</param>
/// <param name="IsFavorite">True to make it a favorite. Needs the rating liked, and the person can have only a few.</param>
public sealed record SaveReactionRequest(Rating? Rating, bool DidNotFinish = false, bool IsFavorite = false);
