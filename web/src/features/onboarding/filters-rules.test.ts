import { describe, expect, it } from 'vitest'
import { cleanFilters, normalizeViewers } from './filters-rules'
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
