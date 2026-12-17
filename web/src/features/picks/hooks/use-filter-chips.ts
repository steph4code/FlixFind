import { useTranslation } from 'react-i18next'
import {
  useActiveFilters,
  useFilterOptions,
  useOnboardingStore,
} from '../../onboarding'
import { buildFilterChips } from '../filter-chips'
import { useMoodLabels } from './use-mood-labels'

/** The saved answers behind the picks, as short phrases for the chips: this session's, else the account's. */
export function useFilterChips() {
  const { t } = useTranslation()
  const moodLabels = useMoodLabels()
  const subtitles = useOnboardingStore((s) => s.draft.subtitles)
  const filters = useActiveFilters()
  const options = useFilterOptions()

  const warningLabels = new Map(
    options.data?.contentWarnings.map((w) => [w.value, w.label]),
  )
  return buildFilterChips({ moodLabels, subtitles, filters, warningLabels }, t)
}
