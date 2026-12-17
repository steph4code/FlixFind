import { beforeEach, describe, expect, it } from 'vitest'
import { isFiltered, useWatchlistViewStore } from './store'

beforeEach(() => useWatchlistViewStore.getState().clearFilters())

describe('watchlist view store', () => {
  it('starts unfiltered, newest first', () => {
    const s = useWatchlistViewStore.getState()
    expect(isFiltered(s)).toBe(false)
    expect(s.sort).toBe('recent')
  })
  it('clears filters but keeps the sort', () => {
    const s = useWatchlistViewStore.getState()
    s.setFilters({ kind: 'movie', onlyMine: true, country: 'FR' })
    s.setSort('title')
    expect(isFiltered(useWatchlistViewStore.getState())).toBe(true)
    s.clearFilters()
    const after = useWatchlistViewStore.getState()
    expect(isFiltered(after)).toBe(false)
    expect(after.sort).toBe('title')
    s.setSort('recent')
  })
})
