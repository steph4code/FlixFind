import { describe, expect, it } from 'vitest'
import i18n from '@/lib/i18n'
import { countCountries, firstOwnedService, pickMeta } from './pick-meta'

const t = i18n.t.bind(i18n)
const title = {
  titleId: 1,
  kind: 'tv' as const,
  title: "Kim's Convenience",
  year: 2016,
  posterPath: null,
  imdbRating: 8.2,
  imdbVotes: 1000,
  overview: null,
  tagline: null,
  originCountry: 'CA',
  serviceSlugs: ['max', 'netflix'],
}

describe('pickMeta', () => {
  it('joins kind, country, year and rating', () => {
    expect(pickMeta(title, t, 'en')).toBe('Series · Canada · 2016 · IMDb 8.2')
  })
  it('leaves out what is unknown', () => {
    expect(pickMeta({ ...title, year: null, imdbRating: null }, t, 'en')).toBe(
      'Series · Canada',
    )
  })
})

describe('firstOwnedService', () => {
  it('finds a service the person has', () => {
    expect(
      firstOwnedService(title, [{ slug: 'netflix', name: 'Netflix' }]),
    ).toEqual({ slug: 'netflix', name: 'Netflix' })
  })
  it('is undefined when they have none of them', () => {
    expect(
      firstOwnedService(title, [{ slug: 'viki', name: 'Viki' }]),
    ).toBeUndefined()
    expect(firstOwnedService(title, [])).toBeUndefined()
  })
})

describe('countCountries', () => {
  it('counts distinct countries', () => {
    expect(
      countCountries([
        { originCountry: 'CA' },
        { originCountry: 'FR' },
        { originCountry: 'CA' },
      ]),
    ).toBe(2)
  })
})
