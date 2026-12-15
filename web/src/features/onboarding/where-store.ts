import { create } from 'zustand'
import { createJSONStorage, persist } from 'zustand/middleware'

// Step 2 answers while they are being filled in.
export type WhereDraft = {
  homeCountry: string | null
  serviceIds: number[]
  /** True while the country is our guess from the browser and the person hasn't changed it. */
  countryGuessed: boolean
}

export const DEFAULT_WHERE: WhereDraft = {
  homeCountry: null,
  serviceIds: [],
  countryGuessed: false,
}

export const WHERE_STORAGE_KEY = 'flixfind-onboarding-where'

type WhereState = WhereDraft & {
  setWhere: (patch: Partial<WhereDraft>) => void
  clearWhere: () => void
}

export const useWhereStore = create<WhereState>()(
  persist(
    (set) => ({
      ...DEFAULT_WHERE,
      setWhere: (patch) => set(patch),
      clearWhere: () => set(DEFAULT_WHERE),
    }),
    {
      name: WHERE_STORAGE_KEY,
      version: 1,
      // Session storage: survives a refresh, ends with the tab.
      storage: createJSONStorage(() => sessionStorage),
      partialize: ({ homeCountry, serviceIds, countryGuessed }) => ({
        homeCountry,
        serviceIds,
        countryGuessed,
      }),
    },
  ),
)
