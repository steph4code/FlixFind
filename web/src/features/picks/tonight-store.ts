import { create } from 'zustand'
import { createJSONStorage, persist } from 'zustand/middleware'

export const KINDS = ['either', 'tv', 'movie'] as const
export const VIEWERS = ['solo', 'partner', 'friends', 'kids'] as const

export type TonightKind = (typeof KINDS)[number]
export type TonightViewer = (typeof VIEWERS)[number]

/** What changes from one night to the next besides the moods: show or movie, and who is watching. */
export type TonightAnswers = {
  kind: TonightKind
  viewer: TonightViewer
}

export const DEFAULT_TONIGHT: TonightAnswers = {
  kind: 'either',
  viewer: 'solo',
}

export const TONIGHT_STORAGE_KEY = 'flixfind-tonight'

type TonightState = TonightAnswers & {
  setTonight: (patch: Partial<TonightAnswers>) => void
  clearTonight: () => void
}

export const useTonightStore = create<TonightState>()(
  persist(
    (set) => ({
      ...DEFAULT_TONIGHT,
      setTonight: (patch) => set(patch),
      clearTonight: () => set(DEFAULT_TONIGHT),
    }),
    {
      name: TONIGHT_STORAGE_KEY,
      version: 1,
      // Session storage, like the draft the answers go with: survives a refresh, ends with the tab.
      storage: createJSONStorage(() => sessionStorage),
      partialize: ({ kind, viewer }) => ({ kind, viewer }),
    },
  ),
)
