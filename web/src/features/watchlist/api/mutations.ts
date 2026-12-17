import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  addToMyWatchlistMutation,
  getMyWatchlistQueryKey,
  removeFromMyWatchlistMutation,
} from '@/lib/api/generated/@tanstack/react-query.gen'
import type { MyWatchlistDto } from '@/lib/api/generated/types.gen'
import { withoutTitle, withTitle } from '../watchlist'

// Every write shares one key and one scope so they reach the server one at a time, in the order the person made them.
const WRITE = {
  mutationKey: ['watchlist', 'write'],
  scope: { id: 'watchlist' },
}

function useWatchlistCache() {
  const queryClient = useQueryClient()
  const key = getMyWatchlistQueryKey()

  return {
    /** Changes the list now, and returns what to put back if the save fails. */
    async change(
      update: (ids: MyWatchlistDto['titleIds']) => MyWatchlistDto['titleIds'],
    ) {
      await queryClient.cancelQueries({ queryKey: key })
      const previous = queryClient.getQueryData<MyWatchlistDto>(key)
      if (previous) {
        queryClient.setQueryData<MyWatchlistDto>(key, {
          titleIds: update(previous.titleIds),
        })
      }
      return { previous }
    },
    restore(previous: MyWatchlistDto | undefined) {
      if (previous) queryClient.setQueryData(key, previous)
    },
    /** Reads the truth again, but only once the last write has finished, so a late answer cannot undo a newer tap. */
    async settle() {
      if (queryClient.isMutating({ mutationKey: ['watchlist'] }) > 1) return
      await queryClient.invalidateQueries({ queryKey: key })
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
    onError: (_error, _vars, context) => cache.restore(context?.previous),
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
      cache.change((ids) => withoutTitle(ids, path.titleId)),
    onError: (_error, _vars, context) => cache.restore(context?.previous),
    onSettled: () => cache.settle(),
  })
}
