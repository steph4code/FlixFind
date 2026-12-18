import type { TFunction } from 'i18next'
import { ANY, type FiltersValues } from '../onboarding'
import type { SearchFilters } from './search-filters'

type Input = {
  moodLabels: readonly string[]
  /** What is sent with the search. A chip for a hard filter shows only when it is in here. */
  searchFilters: SearchFilters
  /** The filters form's answers, for the chips that are not sent as filters. */
  filters: FiltersValues
  /** Content warning slug → label, as the filters form offers them. */
  warningLabels: ReadonlyMap<string, string>
}

/**
 * The answers behind these picks, one short phrase each: moods, subtitles, show or movie, who is watching, minimum
 * episodes, the lowest rating, then what is left out. The hard filters come from `searchFilters`, the same value the
 * request is built from, so a chip is shown only when its filter is really sent.
 */
export function buildFilterChips(
  { moodLabels, searchFilters, filters, warningLabels }: Input,
  t: TFunction,
): string[] {
  const chips = [
    ...moodLabels,
    t(`onboarding.subtitles.${searchFilters.subtitles}`),
  ]
  if (searchFilters.kind)
    chips.push(t(`picks.chips.kind.${searchFilters.kind}`))

  for (const viewer of filters.viewers) {
    if (viewer === 'kids') continue
    chips.push(t(`onboarding.filters.viewer.${viewer}`))
  }
  if (searchFilters.youngestViewer) {
    // No band was chosen: the strictest one is sent, and the chip says so.
    const age = filters.youngestViewer
      ? t(`onboarding.filters.age.${searchFilters.youngestViewer}`, {
          defaultValue: searchFilters.youngestViewer,
        }).toLowerCase()
      : t('picks.chips.allAges')
    chips.push(t('picks.chips.kids', { age }))
  }

  if (searchFilters.minEpisodes !== undefined) {
    chips.push(
      t('picks.chips.minEpisodes', { count: searchFilters.minEpisodes }),
    )
  }
  if (filters.minRating !== ANY) {
    chips.push(t('picks.chips.minRating', { value: filters.minRating }))
  }
  for (const slug of filters.leaveOut) {
    chips.push(
      t('picks.chips.leaveOut', {
        warning: (warningLabels.get(slug) ?? slug).toLowerCase(),
      }),
    )
  }
  return chips
}
