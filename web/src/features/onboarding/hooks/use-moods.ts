import { useQuery } from '@tanstack/react-query'
import { useCallback, useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import type { ToggleGroupOption } from '@/components/toggle-group'
import { moodsQueryOptions } from '../api/queries'
import { useOnboardingStore } from '../store'

/**
 * The moods to offer, as options ready for a ToggleGroup. Each label is the translation of
 * `tags.<slug>` when one exists, otherwise the English label from the API, so a tag added in the
 * database shows up right away. Moods saved in the draft that are no longer offered are dropped.
 */
export function useMoods() {
  const { t } = useTranslation()
  const keepOnlyMoods = useOnboardingStore((state) => state.keepOnlyMoods)

  const select = useCallback(
    (tags: { slug: string; label: string }[]): ToggleGroupOption<string>[] =>
      tags.map((tag) => ({
        value: tag.slug,
        label: t(`tags.${tag.slug}`, { defaultValue: tag.label }),
      })),
    [t],
  )

  const query = useQuery({ ...moodsQueryOptions(), select })

  const options = query.data
  useEffect(() => {
    if (options) keepOnlyMoods(options.map((option) => option.value))
  }, [options, keepOnlyMoods])

  return query
}
