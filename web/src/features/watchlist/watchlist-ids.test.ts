import { describe, expect, it } from 'vitest'
import { hasTitle, withoutTitle, withTitle } from './watchlist-ids'

describe('watchlist helpers', () => {
  it('puts a new title first', () => {
    expect(withTitle([1, 2], 3)).toEqual([3, 1, 2])
  })

  it('leaves the list alone when the title is already there, even as text', () => {
    const ids = [1, 2]
    expect(withTitle(ids, '2')).toBe(ids)
  })

  it('takes a title off, matching numbers and text alike', () => {
    expect(withoutTitle([1, '2', 3], 2)).toEqual([1, 3])
    expect(withoutTitle([1], 9)).toEqual([1])
  })

  it('says whether a title is on the list', () => {
    expect(hasTitle([1, 2], '2')).toBe(true)
    expect(hasTitle([], 2)).toBe(false)
  })
})
