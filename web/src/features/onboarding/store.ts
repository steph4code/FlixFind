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
}

export const useOnboardingStore = create<OnboardingState>()(
  persist(
    (set) => ({
      draft: DEFAULT_DRAFT,
      setDraft: (patch) =>
        set((state) => ({ draft: { ...state.draft, ...patch } })),
      clearDraft: () => set({ draft: DEFAULT_DRAFT }),
    }),
    {
      name: DRAFT_STORAGE_KEY,
      version: 1,
      // Session storage: the draft survives a refresh but ends with the tab.
      storage: createJSONStorage(() => sessionStorage),
      partialize: (state) => ({ draft: state.draft }),
    },
  ),
)
