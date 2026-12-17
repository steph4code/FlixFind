import { useMoods, useOnboardingStore } from '../../onboarding'

/** The labels of the moods in the saved answers, in the order chosen. Falls back to the slug while the moods load. */
export function useMoodLabels() {
  const slugs = useOnboardingStore((s) => s.draft.moods)
  const moods = useMoods()

  const labelOf = new Map(moods.data?.map((m) => [m.value, m.label]))
  return slugs.map((slug) => labelOf.get(slug) ?? slug)
}
