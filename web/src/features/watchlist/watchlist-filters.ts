import type { WatchlistTitleDto } from '@/lib/api/generated/types.gen'
import { firstOwnedService, type OwnedServiceLike } from '@/lib/title-meta'

/** The "any" choice for the kind and country filters. */
export const ALL = 'all'

export type WatchlistKindFilter = typeof ALL | WatchlistTitleDto['kind']
export type WatchlistSort = 'recent' | 'title' | 'rating'

export type WatchlistFilters = {
  kind: WatchlistKindFilter
  /** Only titles on a service the person has. */
  onlyMine: boolean
  /** An origin country code, or `ALL`. */
  country: string
}

type Items = readonly WatchlistTitleDto[]
type Services = readonly OwnedServiceLike[]

/** How many saved titles are on a service the person has. */
export function countOnMyServices(items: Items, myServices: Services) {
  return items.filter((item) => firstOwnedService(item, myServices)).length
}

/** The titles that pass every filter. Keeps the order it was given. */
export function filterWatchlist(
  items: Items,
  { kind, onlyMine, country }: WatchlistFilters,
  myServices: Services,
) {
  return items.filter(
    (item) =>
      (kind === ALL || item.kind === kind) &&
      (country === ALL || item.originCountry === country) &&
      (!onlyMine || firstOwnedService(item, myServices) !== undefined),
  )
}

const rating = (item: WatchlistTitleDto) =>
  item.imdbRating == null ? null : Number(item.imdbRating)

/**
 * A sorted copy. "recent" is newest saved first, "title" is A to Z in the person's language, "rating" is the
 * highest IMDb rating first with unrated titles last. Ties fall back to newest saved first.
 */
export function sortWatchlist(
  items: Items,
  sort: WatchlistSort,
  language = 'en',
) {
  const byRecent = (a: WatchlistTitleDto, b: WatchlistTitleDto) =>
    Date.parse(b.addedAt) - Date.parse(a.addedAt)

  const compare: Record<
    WatchlistSort,
    (a: WatchlistTitleDto, b: WatchlistTitleDto) => number
  > = {
    recent: byRecent,
    title: (a, b) => a.title.localeCompare(b.title, language),
    rating: (a, b) => {
      const x = rating(a)
      const y = rating(b)
      if (x === y) return 0
      if (x === null) return 1
      if (y === null) return -1
      return y - x
    },
  }
  return [...items].sort((a, b) => compare[sort](a, b) || byRecent(a, b))
}

/** The distinct origin countries among the titles, as codes. */
export function countryCodes(items: Items) {
  return [...new Set(items.map((item) => item.originCountry).filter(Boolean))]
}
