import { describe, expect, it } from 'vitest'
import { posterUrl } from './tmdb'

describe('posterUrl', () => {
  it('builds the TMDB address from a path', () => {
    expect(posterUrl('/abc.jpg')).toBe(
      'https://image.tmdb.org/t/p/w342/abc.jpg',
    )
    expect(posterUrl('/abc.jpg', 'w185')).toBe(
      'https://image.tmdb.org/t/p/w185/abc.jpg',
    )
  })

  it('returns nothing when there is no poster', () => {
    expect(posterUrl(null)).toBeUndefined()
    expect(posterUrl(undefined)).toBeUndefined()
  })
})
