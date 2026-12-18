import { describe, expect, it } from 'vitest'
import { limitMoods } from './moods'

describe('limitMoods', () => {
  it('leaves two or fewer alone', () => {
    expect(limitMoods(['a'])).toEqual(['a'])
    expect(limitMoods(['a', 'b'])).toEqual(['a', 'b'])
  })

  it('drops the oldest when a third is chosen', () => {
    expect(limitMoods(['a', 'b', 'c'])).toEqual(['b', 'c'])
  })
})
