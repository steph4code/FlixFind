import { describe, expect, it } from 'vitest'
import {
  applyChange,
  isEmpty,
  NO_REACTION,
  toState,
  withoutReaction,
  withReaction,
  type ReactionDto,
} from './reactions'

const dto = (
  titleId: number,
  rating: ReactionDto['rating'] = 'liked',
): ReactionDto => ({ titleId, rating, didNotFinish: false, isFavorite: false })

describe('toState', () => {
  it('is empty with no reaction', () => {
    expect(toState(undefined)).toEqual(NO_REACTION)
  })

  it('copies a reaction without its title', () => {
    expect(
      toState({
        titleId: 3,
        rating: 'okay',
        didNotFinish: true,
        isFavorite: false,
      }),
    ).toEqual({ rating: 'okay', didNotFinish: true, isFavorite: false })
  })
})

describe('isEmpty', () => {
  it('is empty only without a rating and without did-not-finish', () => {
    expect(isEmpty(NO_REACTION)).toBe(true)
    expect(isEmpty({ ...NO_REACTION, rating: 'okay' })).toBe(false)
    expect(isEmpty({ ...NO_REACTION, didNotFinish: true })).toBe(false)
  })
})

describe('applyChange', () => {
  it('keeps the other parts when one changes', () => {
    const current = {
      rating: 'okay',
      didNotFinish: true,
      isFavorite: false,
    } as const
    expect(applyChange(current, { rating: 'disliked' })).toEqual({
      rating: 'disliked',
      didNotFinish: true,
      isFavorite: false,
    })
  })

  it('gives up the favorite when the rating is no longer liked', () => {
    const current = {
      rating: 'liked',
      didNotFinish: false,
      isFavorite: true,
    } as const
    expect(applyChange(current, { rating: 'okay' }).isFavorite).toBe(false)
    expect(applyChange(current, { rating: null }).isFavorite).toBe(false)
    expect(applyChange(current, { didNotFinish: true }).isFavorite).toBe(true)
  })
})

describe('withReaction and withoutReaction', () => {
  it('puts a changed reaction first and never duplicates a title', () => {
    const list = [dto(1), dto(2), dto(3)]
    expect(
      withReaction(list, dto(2, 'disliked')).map((r) => [r.titleId, r.rating]),
    ).toEqual([
      [2, 'disliked'],
      [1, 'liked'],
      [3, 'liked'],
    ])
  })

  it('removes by id, whether the id is a number or text', () => {
    expect(
      withoutReaction([dto(1), dto(2)], '2').map((r) => r.titleId),
    ).toEqual([1])
  })
})
