import type { TFunction } from 'i18next'
import { ANY, type FiltersValues } from '../onboarding'

type Input = {
  moodLabels: readonly string[]
  subtitles: 'any' | 'english'
  filters: FiltersValues
  /** Content warning slug → label, as the filters form offers them. */
  warningLabels: ReadonlyMap<string, string>
}

/**
 * The answers behind these picks, one short phrase each, in the order a person gave them: moods, subtitles, what
 * they are up for, who is watching, the lowest rating, then what is left out. Anything left at "no limit" is skipped.
 */
export function buildFilterChips(
  { moodLabels, subtitles, filters, warningLabels }: Input,
  t: TFunction,
): string[] {
  const chips = [
    ...moodLabels,
    t(`onboarding.subtitles.${subtitles}`),
    t(`picks.chips.kind.${filters.kind}`),
    ...filters.viewers.map((viewer) =>
      t(`onboarding.filters.viewer.${viewer}`),
    ),
  ]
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
