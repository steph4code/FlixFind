import { useQuery } from '@tanstack/react-query'
import { myReactionsQueryOptions } from '../api/queries'
import { applyChange, toState, type Rating } from '../reactions'
import { useWriteReaction } from './use-write-reaction'

/** What the signed-in person thinks of one title, and how to change it. */
export function useTitleReaction(titleId: number | string) {
  const reactions = useQuery({
    ...myReactionsQueryOptions(),
    select: (data) =>
      toState(
        data.reactions.find((r) => String(r.titleId) === String(titleId)),
      ),
  })
  const { write, clear, isSaveError } = useWriteReaction()
  const state = reactions.data

  return {
    /** Undefined while loading. */
    state,
    isLoading: reactions.isPending,
    isLoadError: reactions.isError,
    isSaveError,
    setRating: (rating: Rating | null) =>
      state && write(titleId, applyChange(state, { rating })),
    setDidNotFinish: (didNotFinish: boolean) =>
      state && write(titleId, applyChange(state, { didNotFinish })),
    /** Takes back everything they said about it. */
    clear: () => clear(titleId),
  }
}
