import { beforeEach, describe, expect, it } from 'vitest'
import {
  DEFAULT_FILTERS,
  FILTERS_STORAGE_KEY,
  readFilters,
  useFiltersStore,
} from './filters-store'

beforeEach(() => {
  sessionStorage.clear()
  useFiltersStore.setState({ ...DEFAULT_FILTERS, touched: false })
})

describe('useFiltersStore', () => {
  it('starts with sensible defaults: no limits and nothing left out', () => {
    expect(readFilters()).toEqual(DEFAULT_FILTERS)
    expect(DEFAULT_FILTERS).toMatchObject({
      kind: 'either',
      viewers: [],
      minRating: 'any',
      leaveOut: [],
    })
  })

  it('setFilters merges a partial patch', () => {
    useFiltersStore.getState().setFilters({ kind: 'tv' })
    useFiltersStore.getState().setFilters({ leaveOut: ['drug-use'] })
    expect(readFilters()).toEqual({
      ...DEFAULT_FILTERS,
      kind: 'tv',
      leaveOut: ['drug-use'],
    })
  })

  it('remembers that this session has written answers, until they are cleared', () => {
    expect(useFiltersStore.getState().touched).toBe(false)
    useFiltersStore.getState().setFilters({ kind: 'tv' })
    expect(useFiltersStore.getState().touched).toBe(true)
    useFiltersStore.getState().clearFilters()
    expect(useFiltersStore.getState().touched).toBe(false)
  })

  it('clearFilters goes back to the defaults', () => {
    useFiltersStore.getState().setFilters({ minRating: '7', viewers: ['kids'] })
    useFiltersStore.getState().clearFilters()
    expect(readFilters()).toEqual(DEFAULT_FILTERS)
  })

  it('keeps only the answers in session storage, not the functions', () => {
    useFiltersStore.getState().setFilters({ minVotes: '10000' })
    const saved = JSON.parse(sessionStorage.getItem(FILTERS_STORAGE_KEY)!)
    expect(Object.keys(saved.state).sort()).toEqual(
      [...Object.keys(DEFAULT_FILTERS), 'touched'].sort(),
    )
    expect(saved.state.minVotes).toBe('10000')
  })
})
