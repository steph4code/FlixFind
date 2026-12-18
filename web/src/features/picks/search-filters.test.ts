import { describe, expect, it } from 'vitest'
import { DEFAULT_FILTERS } from '../onboarding/filters-store'
import { buildSearchFilters } from './search-filters'
import { DEFAULT_TONIGHT } from './tonight-store'

const base = {
  tonight: DEFAULT_TONIGHT,
  filters: DEFAULT_FILTERS,
  subtitles: 'any' as const,
}

describe('buildSearchFilters', () => {
  it('sends only the subtitles choice when nothing else is set', () => {
    expect(buildSearchFilters(base)).toEqual({ subtitles: 'any' })
  })

  it('sends the English choice for this search', () => {
    expect(buildSearchFilters({ ...base, subtitles: 'english' })).toEqual({
      subtitles: 'english',
    })
  })

  it("uses tonight's kind first", () => {
    const result = buildSearchFilters({
      ...base,
      tonight: { ...DEFAULT_TONIGHT, kind: 'movie' },
      filters: { ...DEFAULT_FILTERS, kind: 'tv' },
    })
    expect(result.kind).toBe('movie')
  })

  it("falls back to the filters' kind when tonight is either", () => {
    const result = buildSearchFilters({
      ...base,
      filters: { ...DEFAULT_FILTERS, kind: 'tv' },
    })
    expect(result.kind).toBe('tv')
  })

  it('leaves the kind out when both are either', () => {
    expect(buildSearchFilters(base)).not.toHaveProperty('kind')
  })

  it('sends the youngest viewer when kids are watching tonight', () => {
    const result = buildSearchFilters({
      ...base,
      tonight: { ...DEFAULT_TONIGHT, viewer: 'kids' },
      filters: { ...DEFAULT_FILTERS, youngestViewer: '7-9' },
    })
    expect(result.youngestViewer).toBe('7-9')
  })

  it('sends the youngest viewer when the filters name kids', () => {
    const result = buildSearchFilters({
      ...base,
      filters: {
        ...DEFAULT_FILTERS,
        viewers: ['kids'],
        youngestViewer: '10-12',
      },
    })
    expect(result.youngestViewer).toBe('10-12')
  })

  it('sends the strictest band when kids are watching and no age is known', () => {
    const result = buildSearchFilters({
      ...base,
      tonight: { ...DEFAULT_TONIGHT, viewer: 'kids' },
    })
    expect(result.youngestViewer).toBe('under-7')
  })

  it('ignores a saved age when no kids are watching', () => {
    const result = buildSearchFilters({
      ...base,
      tonight: { ...DEFAULT_TONIGHT, viewer: 'partner' },
      filters: { ...DEFAULT_FILTERS, youngestViewer: '7-9' },
    })
    expect(result).not.toHaveProperty('youngestViewer')
  })

  it('sends the minimum episodes as a number', () => {
    const result = buildSearchFilters({
      ...base,
      filters: { ...DEFAULT_FILTERS, minEpisodes: '10' },
    })
    expect(result.minEpisodes).toBe(10)
  })

  it('leaves the minimum episodes out for no limit', () => {
    expect(buildSearchFilters(base)).not.toHaveProperty('minEpisodes')
  })

  it('leaves the minimum episodes out for films', () => {
    const result = buildSearchFilters({
      ...base,
      tonight: { ...DEFAULT_TONIGHT, kind: 'movie' },
      filters: { ...DEFAULT_FILTERS, minEpisodes: '10' },
    })
    expect(result).not.toHaveProperty('minEpisodes')
  })
})
