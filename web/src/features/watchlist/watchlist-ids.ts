import type { MyWatchlistDto } from '@/lib/api/generated/types.gen'

export type WatchlistIds = MyWatchlistDto['titleIds']

const same = (a: number | string, b: number | string) => String(a) === String(b)

/** Whether a title is on the list. Ids can arrive as numbers or strings, so they are compared as text. */
export function hasTitle(ids: WatchlistIds, titleId: number | string) {
  return ids.some((id) => same(id, titleId))
}

/** The list with the title at the front (newest first). Adding one that is there leaves the list as it was. */
export function withTitle(ids: WatchlistIds, titleId: number | string) {
  return hasTitle(ids, titleId) ? ids : [titleId, ...ids]
}

/** The list without the title. */
export function withoutTitle(ids: WatchlistIds, titleId: number | string) {
  return ids.filter((id) => !same(id, titleId))
}
