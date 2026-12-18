import { useOnboardingStore } from '../../onboarding'
import { buildSearchText } from '../search-text'
import { useTonightStore } from '../tonight-store'
import { useMoodLabels } from './use-mood-labels'

/** The search line for the saved answers: mood labels (falling back to the slug while they load), notes, subtitles, show or movie and who is watching. */
export function useSearchText() {
  const draft = useOnboardingStore((s) => s.draft)
  const kind = useTonightStore((s) => s.kind)
  const viewer = useTonightStore((s) => s.viewer)
  const moodLabels = useMoodLabels()

  return buildSearchText({
    moodLabels,
    notes: draft.notes,
    subtitles: draft.subtitles,
    kind,
    viewer,
  })
}
