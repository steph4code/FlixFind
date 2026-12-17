import type { TFunction } from 'i18next'
import type { OwnedService } from '../onboarding'
import { countryName } from '@/lib/country-name'
import type { TitleCardDto } from '@/lib/api/generated/types.gen'

/** "Series · Canada · 2016 · IMDb 8.2": kind, country, year and rating. Leaves out what is unknown. */
export function pickMeta(
  title: TitleCardDto,
  t: TFunction,
  language: string,
): string {
  const rating =
    title.imdbRating == null
      ? null
      : t('picks.card.imdb', { value: Number(title.imdbRating).toFixed(1) })
  return [
    t(`taste.kind.${title.kind}`),
    countryName(title.originCountry, language),
    title.year,
    rating,
  ]
    .filter(Boolean)
    .join(' · ')
}

/** The first of the person's services that carries the title, or undefined when none does. */
export function firstOwnedService(
  title: Pick<TitleCardDto, 'serviceSlugs'>,
  myServices: readonly OwnedService[],
): OwnedService | undefined {
  return myServices.find((service) => title.serviceSlugs.includes(service.slug))
}

/** How many different countries the titles come from. */
export function countCountries(
  titles: readonly Pick<TitleCardDto, 'originCountry'>[],
) {
  return new Set(titles.map((title) => title.originCountry).filter(Boolean))
    .size
}
