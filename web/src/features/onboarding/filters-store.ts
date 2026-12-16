import { create } from 'zustand'
import { createJSONStorage, persist } from 'zustand/middleware'
import { ANY, type FiltersValues } from './schemas'

// Step 3 answers while they are being filled in. Every choice is optional, so the defaults are
// "no limit" and nothing left out.
export const DEFAULT_FILTERS: FiltersValues = {
  kind: 'either',
  viewers: [],
  youngestViewer: '',
  minRating: ANY,
  minVotes: ANY,
  minEpisodes: ANY,
  leaveOut: [],
}

export const FILTERS_STORAGE_KEY = 'flixfind-onboarding-filters'

type FiltersState = FiltersValues & {
  /** True once the form has written answers this session, so they win over the account's saved defaults. */
  touched: boolean
  setFilters: (patch: Partial<FiltersValues>) => void
  clearFilters: () => void
}

export const useFiltersStore = create<FiltersState>()(
  persist(
    (set) => ({
      ...DEFAULT_FILTERS,
      touched: false,
      setFilters: (patch) => set({ ...patch, touched: true }),
      clearFilters: () => set({ ...DEFAULT_FILTERS, touched: false }),
    }),
    {
      name: FILTERS_STORAGE_KEY,
      version: 1,
      // Session storage: survives a refresh, ends with the tab.
      storage: createJSONStorage(() => sessionStorage),
      partialize: (state): FiltersValues & { touched: boolean } => ({
        touched: state.touched,
        kind: state.kind,
        viewers: state.viewers,
        youngestViewer: state.youngestViewer,
        minRating: state.minRating,
        minVotes: state.minVotes,
        minEpisodes: state.minEpisodes,
        leaveOut: state.leaveOut,
      }),
    },
  ),
)

/** The saved answers without the store's functions, as a form's starting values. */
export function readFilters(): FiltersValues {
  const state = useFiltersStore.getState()
  return {
    kind: state.kind,
    viewers: state.viewers,
    youngestViewer: state.youngestViewer,
    minRating: state.minRating,
    minVotes: state.minVotes,
    minEpisodes: state.minEpisodes,
    leaveOut: state.leaveOut,
  }
}
