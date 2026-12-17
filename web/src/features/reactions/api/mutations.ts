import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  clearMyReactionMutation,
  getMyFavoritesQueryKey,
  getMyReactionsQueryKey,
  saveMyReactionMutation,
} from '@/lib/api/generated/@tanstack/react-query.gen'
import type { MyReactionsDto } from '@/lib/api/generated/types.gen'
import { withoutReaction, withReaction } from '../reactions'

// Every write shares one key and one scope: writes replace the whole reaction, so they must reach the server one at a
// time, in the order the person made them.
const WRITE = {
  mutationKey: ['reactions', 'write'],
  scope: { id: 'reactions' },
}

function useReactionCache() {
  const queryClient = useQueryClient()
  const key = getMyReactionsQueryKey()

  return {
    /** Changes the list now, and returns what to put back if the save fails. */
    async change(
      update: (
        reactions: MyReactionsDto['reactions'],
      ) => MyReactionsDto['reactions'],
    ) {
      await queryClient.cancelQueries({ queryKey: key })
      const previous = queryClient.getQueryData<MyReactionsDto>(key)
      if (previous) {
        queryClient.setQueryData<MyReactionsDto>(key, {
          reactions: update(previous.reactions),
        })
      }
      return { previous }
    },
    restore(previous: MyReactionsDto | undefined) {
      if (previous) queryClient.setQueryData(key, previous)
    },
    /** Reads the truth again, but only once the last write has finished, so a late answer cannot undo a newer tap. */
    async settle() {
      if (queryClient.isMutating({ mutationKey: ['reactions'] }) > 1) return
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: key }),
        queryClient.invalidateQueries({ queryKey: getMyFavoritesQueryKey() }),
      ])
    },
  }
}

/** Set the reaction to a title, replacing the last one. Shows at once and goes back if it fails. Repeating it is safe. */
export function useSaveReaction() {
  const cache = useReactionCache()
  return useMutation({
    ...saveMyReactionMutation(),
    ...WRITE,
    onMutate: ({ path, body }) =>
      cache.change((reactions) =>
        withReaction(reactions, {
          titleId: path.titleId,
          rating: body.rating,
          didNotFinish: body.didNotFinish ?? false,
          isFavorite: body.isFavorite ?? false,
        }),
      ),
    onError: (_error, _vars, context) => cache.restore(context?.previous),
    onSettled: () => cache.settle(),
  })
}

/** Remove the reaction to a title. Shows at once and goes back if it fails. Succeeds even when there was none. */
export function useClearReaction() {
  const cache = useReactionCache()
  return useMutation({
    ...clearMyReactionMutation(),
    ...WRITE,
    onMutate: ({ path }) =>
      cache.change((reactions) => withoutReaction(reactions, path.titleId)),
    onError: (_error, _vars, context) => cache.restore(context?.previous),
    onSettled: () => cache.settle(),
  })
}
