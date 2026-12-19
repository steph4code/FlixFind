import { useOnboardingStore } from '../../onboarding'

/** What the person typed in the notes box, trimmed. Empty when they typed nothing. */
export function useSearchNotes() {
  return useOnboardingStore((s) => s.draft.notes).trim()
}
