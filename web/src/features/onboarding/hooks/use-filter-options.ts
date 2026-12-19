import { useQuery } from '@tanstack/react-query'
import { useCallback } from 'react'
import { useTranslation } from 'react-i18next'
import type { SelectOption } from '@/components/select'
import type { SliderOption } from '@/components/slider'
import type { ToggleGroupOption } from '@/components/toggle-group'
import type { FilterOptionsDto } from '@/lib/api/generated'
import { filterOptionsQueryOptions } from '../api/queries'
import { ANY } from '../schemas'

export type FilterChoices = {
  ageBands: SelectOption<string>[]
  /** "Any", then each lowest rating the API offers. */
  ratings: ToggleGroupOption<string>[]
  /** The same lowest ratings as steps for a slider, read aloud as "7 and up". */
  ratingSteps: SliderOption<string>[]
  votes: ToggleGroupOption<string>[]
  episodes: ToggleGroupOption<string>[]
  contentWarnings: ToggleGroupOption<string>[]
}

/**
 * Everything the filters form offers, as options ready for its controls, from one request.
 * Labels come from our translations by slug or number; a warning added in the database shows its
 * English label until it is translated (same rule as the moods).
 */
export function useFilterOptions() {
  const { t, i18n } = useTranslation()

  const select = useCallback(
    (data: FilterOptionsDto): FilterChoices => {
      const any: ToggleGroupOption<string> = {
        value: ANY,
        label: t('onboarding.filters.any'),
      }
      const compact = new Intl.NumberFormat(i18n.language, {
        notation: 'compact',
      })

      const ratings: ToggleGroupOption<string>[] = [
        any,
        ...data.minRatings.map((rating) => ({
          value: String(rating),
          label: t('onboarding.filters.ratingOption', {
            value: Number(rating).toFixed(1),
          }),
        })),
      ]

      return {
        ratings,
        ratingSteps: ratings.map((option) => ({
          ...option,
          valueText:
            option.value === ANY
              ? option.label
              : t('onboarding.filters.ratingValue', {
                  value: Number(option.value),
                }),
        })),
        ageBands: data.ageBands.map((band) => ({
          value: band.slug,
          label: t(`onboarding.filters.age.${band.slug}`, {
            defaultValue:
              band.maxAge == null
                ? `${band.minAge}+`
                : `${band.minAge}–${band.maxAge}`,
          }),
        })),
        votes: [
          any,
          ...data.minVotes.map((votes) => ({
            value: String(votes),
            label: t('onboarding.filters.votesOption', {
              value: compact.format(Number(votes)),
            }),
          })),
        ],
        episodes: [
          any,
          ...data.minEpisodes.map((episodes) => ({
            value: String(episodes),
            label: t('onboarding.filters.episodesOption', {
              count: Number(episodes),
            }),
          })),
        ],
        contentWarnings: data.contentWarnings.map((tag) => ({
          value: tag.slug,
          label: t(`tags.${tag.slug}`, { defaultValue: tag.label }),
        })),
      }
    },
    [t, i18n.language],
  )

  return useQuery({ ...filterOptionsQueryOptions(), select })
}
