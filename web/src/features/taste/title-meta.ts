import type { TFunction } from 'i18next'
import { countryName } from '@/lib/country-name'
import type { TitleSummaryDto } from '@/lib/api/generated/types.gen'

/** "Series · United States · 2022": what kind of title it is, where it is from and when. Leaves out what is unknown. */
export function titleMeta(
  title: TitleSummaryDto,
  t: TFunction,
  language: string,
): string {
  return [
    t(`taste.kind.${title.kind}`),
    countryName(title.originCountry, language),
    title.year,
  ]
    .filter(Boolean)
    .join(' · ')
}
