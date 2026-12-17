import type { TFunction } from 'i18next'
import type { TitleCardDto } from '@/lib/api/generated/types.gen'
import { countryName } from '@/lib/country-name'

/** A streaming service the person has: its slug (to match a title's `serviceSlugs`) and its display name. */
export type OwnedServiceLike = {
  slug: string
  name: string
}

/** "Series · Canada · 2016 · IMDb 8.2": kind, country, year and rating. Leaves out what is unknown. */
export function pickMeta(
  title: Pick<TitleCardDto, 'kind' | 'originCountry' | 'year' | 'imdbRating'>,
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
export function firstOwnedService<S extends OwnedServiceLike>(
  title: Pick<TitleCardDto, 'serviceSlugs'>,
  myServices: readonly S[],
): S | undefined {
  return myServices.find((service) => title.serviceSlugs.includes(service.slug))
}
