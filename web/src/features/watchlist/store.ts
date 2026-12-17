import { create } from 'zustand'
import {
  ALL,
  type WatchlistFilters,
  type WatchlistSort,
} from './watchlist-filters'

export const DEFAULT_FILTERS: WatchlistFilters = {
  kind: ALL,
  onlyMine: false,
  country: ALL,
}

type WatchlistViewState = WatchlistFilters & {
  sort: WatchlistSort
  setFilters: (patch: Partial<WatchlistFilters>) => void
  setSort: (sort: WatchlistSort) => void
  /** Back to showing everything. The sort stays as the person chose it. */
  clearFilters: () => void
}

/** How the person is looking at their watchlist. Screen state only, so it is not saved anywhere. */
export const useWatchlistViewStore = create<WatchlistViewState>()((set) => ({
  ...DEFAULT_FILTERS,
  sort: 'recent',
  setFilters: (patch) => set(patch),
  setSort: (sort) => set({ sort }),
  clearFilters: () => set(DEFAULT_FILTERS),
}))

/** Whether any filter is narrowing the list. */
export const isFiltered = ({ kind, onlyMine, country }: WatchlistFilters) =>
  kind !== ALL || onlyMine || country !== ALL
