import { create } from 'zustand'
import { createJSONStorage, persist } from 'zustand/middleware'
import type { Mood, Subtitles } from './schemas'

// A draft can be half-filled, so it is looser than the submit schema.
export type OnboardingDraft = {
  moods: Mood[]
  subtitles: Subtitles
  notes: string
}

export const DEFAULT_DRAFT: OnboardingDraft = {
  moods: [],
  subtitles: 'any',
  notes: '',
}

export const DRAFT_STORAGE_KEY = 'flixfind-onboarding-draft'

type OnboardingState = {
  draft: OnboardingDraft
  setDraft: (patch: Partial<OnboardingDraft>) => void
  clearDraft: () => void
  /** Drops saved moods that are no longer offered (for example a retired tag). */
  keepOnlyMoods: (available: readonly Mood[]) => void
}

export const useOnboardingStore = create<OnboardingState>()(
  persist(
    (set) => ({
      draft: DEFAULT_DRAFT,
      setDraft: (patch) =>
        set((state) => ({ draft: { ...state.draft, ...patch } })),
      clearDraft: () => set({ draft: DEFAULT_DRAFT }),
      keepOnlyMoods: (available) =>
        set((state) => {
          const moods = state.draft.moods.filter((mood) =>
            available.includes(mood),
          )
          // Same list: return the current state so subscribers don't re-render.
          return moods.length === state.draft.moods.length
            ? state
            : { draft: { ...state.draft, moods } }
        }),
    }),
    {
      name: DRAFT_STORAGE_KEY,
      version: 1,
      storage: createJSONStorage(() => localStorage),
      partialize: (state) => ({ draft: state.draft }),
    },
  ),
)
