import type { TitleCardDto } from '@/lib/api/generated/types.gen'

/** How many different countries the titles come from. */
export function countCountries(
  titles: readonly Pick<TitleCardDto, 'originCountry'>[],
) {
  return new Set(titles.map((title) => title.originCountry).filter(Boolean))
    .size
}
