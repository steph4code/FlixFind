import { useQuery } from '@tanstack/react-query'
import { useCallback } from 'react'
import { useTranslation } from 'react-i18next'
import type { ToggleGroupOption } from '@/components/toggle-group'
import { moodsQueryOptions } from '../api/queries'

/**
 * The moods to offer, as options ready for a ToggleGroup. Each label is the translation of
 * `tags.<slug>` when one exists, otherwise the English label from the API, so a tag added in the
 * database shows up right away.
 */
export function useMoods() {
  const { t } = useTranslation()

  const select = useCallback(
    (tags: { slug: string; label: string }[]): ToggleGroupOption<string>[] =>
      tags.map((tag) => ({
        value: tag.slug,
        label: t(`tags.${tag.slug}`, { defaultValue: tag.label }),
      })),
    [t],
  )

  return useQuery({ ...moodsQueryOptions(), select })
}
