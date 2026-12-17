import { describe, expect, it } from 'vitest'
import { pickRandom } from './pick-random'

describe('pickRandom', () => {
  it('returns undefined for an empty list', () => {
    expect(pickRandom([])).toBeUndefined()
  })

  it('maps the random number onto the list', () => {
    const items = ['a', 'b', 'c']
    expect(pickRandom(items, () => 0)).toBe('a')
    expect(pickRandom(items, () => 0.5)).toBe('b')
    expect(pickRandom(items, () => 0.99)).toBe('c')
  })

  it('stays inside the list when the random number is 1', () => {
    expect(pickRandom(['a', 'b'], () => 1)).toBe('b')
  })
})
