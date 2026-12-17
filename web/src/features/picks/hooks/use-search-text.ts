import { useOnboardingStore } from '../../onboarding'
import { buildSearchText } from '../search-text'
import { useMoodLabels } from './use-mood-labels'

/** The search line for the saved answers: mood labels (falling back to the slug while they load), notes, subtitles. */
export function useSearchText() {
  const draft = useOnboardingStore((s) => s.draft)
  const moodLabels = useMoodLabels()

  return buildSearchText({
    moodLabels,
    notes: draft.notes,
    subtitles: draft.subtitles,
  })
}
