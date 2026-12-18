import { useOnboardingStore } from '../../onboarding'
import { buildSearchText } from '../search-text'
import { useTonightStore } from '../tonight-store'
import { useMoodLabels } from './use-mood-labels'

/** The search line for the saved answers: mood labels (falling back to the slug while they load), who is watching and notes. */
export function useSearchText() {
  const notes = useOnboardingStore((s) => s.draft.notes)
  const viewer = useTonightStore((s) => s.viewer)
  const moodLabels = useMoodLabels()

  return buildSearchText({ moodLabels, notes, viewer })
}
