import type { ReactionDto } from '@/lib/api/generated/types.gen'
import type { Rating } from '@/lib/api/generated/types.gen'

/** In the order they are offered: best first. */
export const RATINGS = [
  'liked',
  'okay',
  'disliked',
] as const satisfies readonly Rating[]

/** How many favorites a person can have. The API holds the real limit; this one only decides when to stop offering more. */
export const MAX_FAVORITES = 3

export type { Rating, ReactionDto }

/** What a person thinks of one title. All empty means they have not reacted. */
export type ReactionState = {
  rating: Rating | null
  didNotFinish: boolean
  isFavorite: boolean
}

export const NO_REACTION: ReactionState = {
  rating: null,
  didNotFinish: false,
  isFavorite: false,
}

export function toState(reaction: ReactionDto | undefined): ReactionState {
  return reaction
    ? {
        rating: reaction.rating,
        didNotFinish: reaction.didNotFinish,
        isFavorite: reaction.isFavorite,
      }
    : NO_REACTION
}

/** True when there is nothing to save: the person has no rating and did not say they stopped watching. */
export function isEmpty(state: ReactionState): boolean {
  return state.rating === null && !state.didNotFinish
}

/** Applies a change to a reaction. Only a liked title can be a favorite, so a favorite loses that when it is rated differently. */
export function applyChange(
  current: ReactionState,
  change: Partial<ReactionState>,
): ReactionState {
  const next = { ...current, ...change }
  return next.rating === 'liked' ? next : { ...next, isFavorite: false }
}

/** Replaces the reaction to a title in a list, putting it first because the newest comes first. */
export function withReaction(
  reactions: readonly ReactionDto[],
  reaction: ReactionDto,
): ReactionDto[] {
  return [reaction, ...withoutReaction(reactions, reaction.titleId)]
}

export function withoutReaction(
  reactions: readonly ReactionDto[],
  titleId: number | string,
): ReactionDto[] {
  return reactions.filter((r) => String(r.titleId) !== String(titleId))
}
