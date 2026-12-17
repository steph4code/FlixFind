import { useQuery } from '@tanstack/react-query'
import { useAddToWatchlist, useRemoveFromWatchlist } from '../api/mutations'
import { myWatchlistQueryOptions } from '../api/queries'
import { hasTitle } from '../watchlist'

/** The person's watchlist, and how to add to it and remove from it. Changes show at once. */
export function useWatchlist() {
  const list = useQuery(myWatchlistQueryOptions())
  const addTitle = useAddToWatchlist()
  const removeTitle = useRemoveFromWatchlist()
  const ids = list.data?.titleIds

  const has = (titleId: number | string) => !!ids && hasTitle(ids, titleId)
  const add = (titleId: number | string) =>
    addTitle.mutate({ path: { titleId: Number(titleId) } })
  const remove = (titleId: number | string) =>
    removeTitle.mutate({ path: { titleId: Number(titleId) } })

  return {
    /** Undefined while loading. */
    ids,
    has,
    add,
    remove,
    toggle: (titleId: number | string) =>
      has(titleId) ? remove(titleId) : add(titleId),
    isLoading: list.isPending,
    isLoadError: list.isError,
    isSaveError: addTitle.isError || removeTitle.isError,
    retry: () => void list.refetch(),
  }
}
