import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  addToMyWatchlistMutation,
  getMyWatchlistQueryKey,
  getMyWatchlistTitlesQueryKey,
  removeFromMyWatchlistMutation,
} from '@/lib/api/generated/@tanstack/react-query.gen'
import type {
  MyWatchlistDto,
  WatchlistTitleDto,
} from '@/lib/api/generated/types.gen'
import { withoutTitle, withTitle } from '../watchlist-ids'

// Every write shares one key and one scope so they reach the server one at a time, in the order the person made them.
const WRITE = {
  mutationKey: ['watchlist', 'write'],
  scope: { id: 'watchlist' },
}

type Snapshot = {
  ids: MyWatchlistDto | undefined
  titles: WatchlistTitleDto[] | undefined
}

function useWatchlistCache() {
  const queryClient = useQueryClient()
  const idsKey = getMyWatchlistQueryKey()
  const titlesKey = getMyWatchlistTitlesQueryKey()

  return {
    /**
     * Changes the lists now, and returns what to put back if the save fails. The card list can only lose a title
     * here: a new card needs the title's details, so it appears when the list is read again.
     */
    async change(
      update: (ids: MyWatchlistDto['titleIds']) => MyWatchlistDto['titleIds'],
      dropTitle?: (title: WatchlistTitleDto) => boolean,
    ): Promise<Snapshot> {
      await Promise.all([
        queryClient.cancelQueries({ queryKey: idsKey }),
        queryClient.cancelQueries({ queryKey: titlesKey }),
      ])
      const ids = queryClient.getQueryData<MyWatchlistDto>(idsKey)
      const titles = queryClient.getQueryData<WatchlistTitleDto[]>(titlesKey)
      if (ids) {
        queryClient.setQueryData<MyWatchlistDto>(idsKey, {
          titleIds: update(ids.titleIds),
        })
      }
      if (titles && dropTitle) {
        queryClient.setQueryData<WatchlistTitleDto[]>(
          titlesKey,
          titles.filter((title) => !dropTitle(title)),
        )
      }
      return { ids, titles }
    },
    restore(previous: Snapshot | undefined) {
      if (previous?.ids) queryClient.setQueryData(idsKey, previous.ids)
      if (previous?.titles) queryClient.setQueryData(titlesKey, previous.titles)
    },
    /** Reads the truth again, but only once the last write has finished, so a late answer cannot undo a newer tap. */
    async settle() {
      if (queryClient.isMutating({ mutationKey: ['watchlist'] }) > 1) return
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: idsKey }),
        queryClient.invalidateQueries({ queryKey: titlesKey }),
      ])
    },
  }
}

/** Save a title to watch later. Shows at once and goes back if it fails. Repeating it is safe. */
export function useAddToWatchlist() {
  const cache = useWatchlistCache()
  return useMutation({
    ...addToMyWatchlistMutation(),
    ...WRITE,
    onMutate: ({ path }) => cache.change((ids) => withTitle(ids, path.titleId)),
    onError: (_error, _vars, context) => cache.restore(context),
    onSettled: () => cache.settle(),
  })
}

/** Take a title off the watchlist. Shows at once and goes back if it fails. Succeeds even when it was not there. */
export function useRemoveFromWatchlist() {
  const cache = useWatchlistCache()
  return useMutation({
    ...removeFromMyWatchlistMutation(),
    ...WRITE,
    onMutate: ({ path }) =>
      cache.change(
        (ids) => withoutTitle(ids, path.titleId),
        (title) => String(title.titleId) === String(path.titleId),
      ),
    onError: (_error, _vars, context) => cache.restore(context),
    onSettled: () => cache.settle(),
  })
}
