import i18n from 'i18next'
import { describe, expect, it } from 'vitest'
import { titleMeta } from './title-meta'

const t = i18n.t.bind(i18n)
const title = {
  titleId: 1,
  kind: 'tv' as const,
  name: 'The Bear',
  year: 2022,
  originCountry: 'US',
  posterPath: null,
}

describe('titleMeta', () => {
  it('says the kind, the country and the year', () => {
    expect(titleMeta(title, t, 'en')).toBe('Series · United States · 2022')
    expect(titleMeta({ ...title, kind: 'movie' }, t, 'en')).toBe(
      'Film · United States · 2022',
    )
  })

  it('leaves out an unknown year', () => {
    expect(titleMeta({ ...title, year: null }, t, 'en')).toBe(
      'Series · United States',
    )
  })
})
