import { useTranslation } from 'react-i18next'
import { useActiveFilters, useFilterOptions } from '../../onboarding'
import { buildFilterChips } from '../filter-chips'
import { useMoodLabels } from './use-mood-labels'
import { useSearchFilters } from './use-search-filters'

/** The answers behind the picks, as short phrases for the chips. The hard filters come from what the search sends. */
export function useFilterChips() {
  const { t } = useTranslation()
  const moodLabels = useMoodLabels()
  const searchFilters = useSearchFilters()
  const filters = useActiveFilters()
  const options = useFilterOptions()

  const warningLabels = new Map(
    options.data?.contentWarnings.map((w) => [w.value, w.label]),
  )
  return buildFilterChips(
    { moodLabels, searchFilters, filters, warningLabels },
    t,
  )
}
