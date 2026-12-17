import { useQuery } from '@tanstack/react-query'
import {
  myFavoritesQueryOptions,
  myReactionsQueryOptions,
} from '../api/queries'
import { applyChange, MAX_FAVORITES, toState } from '../reactions'
import { useWriteReaction } from './use-write-reaction'

/** The person's favorite titles, and how to add and remove them. */
export function useFavorites() {
  const favorites = useQuery(myFavoritesQueryOptions())
  const reactions = useQuery(myReactionsQueryOptions())
  const { write, isSaveError } = useWriteReaction()

  const reactionTo = (titleId: number | string) =>
    toState(
      reactions.data?.reactions.find(
        (r) => String(r.titleId) === String(titleId),
      ),
    )

  // A removal shows at once through the reactions list; the favorites list catches up when it is read again.
  const list = (favorites.data ?? []).filter(
    (title) => !reactions.data || reactionTo(title.titleId).isFavorite,
  )

  return {
    favorites: list,
    isLoading: favorites.isPending || reactions.isPending,
    isLoadError: favorites.isError || reactions.isError,
    isSaveError,
    retry: () => {
      void favorites.refetch()
      void reactions.refetch()
    },
    isFull: list.length >= MAX_FAVORITES,
    /** A favorite is a liked title, so adding one also likes it. A "didn't finish" they ticked before stays. */
    add: (titleId: number | string) =>
      write(
        titleId,
        applyChange(reactionTo(titleId), { rating: 'liked', isFavorite: true }),
      ),
    /** It stays liked; it just stops being one of the top few. */
    remove: (titleId: number | string) =>
      write(titleId, applyChange(reactionTo(titleId), { isFavorite: false })),
  }
}
