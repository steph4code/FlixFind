import { describe, expect, it } from 'vitest'
import { makeSaved } from './test-utils'
import {
  ALL,
  countOnMyServices,
  countryCodes,
  filterWatchlist,
  sortWatchlist,
} from './watchlist-filters'

const mine = [{ slug: 'netflix', name: 'Netflix' }]
const none = { kind: ALL, onlyMine: false, country: ALL } as const

const items = [
  makeSaved(1, { kind: 'tv', title: 'Zed', imdbRating: 7 }),
  makeSaved(2, {
    kind: 'movie',
    title: 'alpha',
    originCountry: 'FR',
    serviceSlugs: ['max'],
    imdbRating: null,
  }),
  makeSaved(3, { kind: 'movie', title: 'Mid', imdbRating: 9 }),
]

describe('filterWatchlist', () => {
  it('keeps everything when no filter is set', () => {
    expect(filterWatchlist(items, none, mine)).toEqual(items)
  })
  it('filters by kind', () => {
    const result = filterWatchlist(items, { ...none, kind: 'movie' }, mine)
    expect(result.map((i) => i.titleId)).toEqual([2, 3])
  })
  it('filters by country', () => {
    const result = filterWatchlist(items, { ...none, country: 'FR' }, mine)
    expect(result.map((i) => i.titleId)).toEqual([2])
  })
  it('keeps only titles on a service the person has', () => {
    const result = filterWatchlist(items, { ...none, onlyMine: true }, mine)
    expect(result.map((i) => i.titleId)).toEqual([1, 3])
    expect(filterWatchlist(items, { ...none, onlyMine: true }, [])).toEqual([])
  })
  it('combines filters', () => {
    const result = filterWatchlist(
      items,
      { kind: 'movie', onlyMine: true, country: ALL },
      mine,
    )
    expect(result.map((i) => i.titleId)).toEqual([3])
  })
})

describe('sortWatchlist', () => {
  it('puts the most recently added first', () => {
    expect(sortWatchlist(items, 'recent').map((i) => i.titleId)).toEqual([
      3, 2, 1,
    ])
  })
  it('sorts by title A to Z, ignoring case', () => {
    expect(sortWatchlist(items, 'title').map((i) => i.title)).toEqual([
      'alpha',
      'Mid',
      'Zed',
    ])
  })
  it('sorts by IMDb rating with unrated last', () => {
    expect(sortWatchlist(items, 'rating').map((i) => i.titleId)).toEqual([
      3, 1, 2,
    ])
  })
  it('does not change the list it was given', () => {
    const copy = [...items]
    sortWatchlist(items, 'title')
    expect(items).toEqual(copy)
  })
})

describe('counts', () => {
  it('counts the titles on my services', () => {
    expect(countOnMyServices(items, mine)).toBe(2)
    expect(countOnMyServices(items, [])).toBe(0)
  })
  it('lists distinct countries', () => {
    expect(countryCodes(items)).toEqual(['CA', 'FR'])
  })
})
