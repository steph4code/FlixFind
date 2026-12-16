import { describe, expect, it } from 'vitest'
import {
  cleanFilters,
  filtersToRequest,
  normalizeViewers,
  resolveFiltersDefaults,
  savedToFilters,
} from './filters-rules'
import { DEFAULT_FILTERS } from './filters-store'

describe('normalizeViewers', () => {
  it('lets people combine partner, friends and kids', () => {
    expect(normalizeViewers(['partner', 'kids'], ['partner'])).toEqual([
      'partner',
      'kids',
    ])
  })

  it('clears the others when "Just me" is picked', () => {
    expect(
      normalizeViewers(['partner', 'kids', 'solo'], ['partner', 'kids']),
    ).toEqual(['solo'])
  })

  it('clears "Just me" when anyone else is picked', () => {
    expect(normalizeViewers(['solo', 'friends'], ['solo'])).toEqual(['friends'])
  })

  it('allows "Just me" alone, and nobody', () => {
    expect(normalizeViewers(['solo'], [])).toEqual(['solo'])
    expect(normalizeViewers([], ['solo'])).toEqual([])
  })
})

describe('cleanFilters', () => {
  it('keeps the age while kids are watching', () => {
    const values = {
      ...DEFAULT_FILTERS,
      viewers: ['kids' as const],
      youngestViewer: '7-9',
    }
    expect(cleanFilters(values)).toEqual(values)
  })

  it('drops the age when no kids are watching', () => {
    expect(
      cleanFilters({
        ...DEFAULT_FILTERS,
        viewers: ['partner'],
        youngestViewer: '7-9',
      }).youngestViewer,
    ).toBe('')
  })
})

describe('filtersToRequest', () => {
  it('turns "any" into no limit and the choices into numbers', () => {
    expect(
      filtersToRequest({
        ...DEFAULT_FILTERS,
        minRating: '7',
        minVotes: 'any',
        leaveOut: ['drug-use'],
      }),
    ).toEqual({ minRating: 7, minVotes: null, leaveOut: ['drug-use'] })
  })

  it('leaves out what describes this evening', () => {
    const request = filtersToRequest({
      ...DEFAULT_FILTERS,
      kind: 'tv',
      viewers: ['kids'],
      youngestViewer: '7-9',
      minEpisodes: '10',
    })
    expect(Object.keys(request).sort()).toEqual([
      'leaveOut',
      'minRating',
      'minVotes',
    ])
  })
})

describe('savedToFilters', () => {
  it('turns no limit into "any" and numbers into the form\'s text', () => {
    expect(
      savedToFilters({ minRating: null, minVotes: 10000, leaveOut: ['a'] }),
    ).toEqual({ minRating: 'any', minVotes: '10000', leaveOut: ['a'] })
  })

  it('accepts the numbers as text, as the generated client may type them', () => {
    expect(
      savedToFilters({ minRating: '8', minVotes: '1000', leaveOut: [] }),
    ).toMatchObject({ minRating: '8', minVotes: '1000' })
  })

  it('drops a limit the filters no longer offer', () => {
    expect(
      savedToFilters(
        { minRating: 9, minVotes: 1000, leaveOut: [] },
        { ratings: ['any', '6', '7', '8'], votes: ['any', '1000'] },
      ),
    ).toMatchObject({ minRating: 'any', minVotes: '1000' })
  })
})

describe('resolveFiltersDefaults', () => {
  const saved = { minRating: 7, minVotes: null, leaveOut: ['drug-use'] }
  const draft = { ...DEFAULT_FILTERS, kind: 'movie' as const }

  it("uses this session's answers once the form has written any", () => {
    const touched = { ...draft, minRating: '8' }
    expect(
      resolveFiltersDefaults({ draft: touched, touched: true, saved }),
    ).toEqual(touched)
  })

  it('fills rating, votes and warnings from the account, and nothing else', () => {
    expect(resolveFiltersDefaults({ draft, touched: false, saved })).toEqual({
      ...draft,
      minRating: '7',
      minVotes: 'any',
      leaveOut: ['drug-use'],
    })
  })

  it('starts from the app defaults when nothing is saved', () => {
    expect(resolveFiltersDefaults({ draft, touched: false })).toEqual(draft)
  })
})
