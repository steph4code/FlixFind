import { useClearReaction, useSaveReaction } from '../api/mutations'
import { isEmpty, type ReactionState } from '../reactions'

/** Saves what a person thinks of a title: the whole picture at once, or clears it when nothing is left. */
export function useWriteReaction() {
  const save = useSaveReaction()
  const clear = useClearReaction()

  return {
    write(titleId: number | string, state: ReactionState) {
      const id = Number(titleId)
      if (isEmpty(state)) {
        clear.mutate({ path: { titleId: id } })
      } else {
        save.mutate({ path: { titleId: id }, body: state })
      }
    },
    clear(titleId: number | string) {
      clear.mutate({ path: { titleId: Number(titleId) } })
    },
    isSaveError: save.isError || clear.isError,
    /** The error from the last failed save, when the API explained itself. */
    saveError: save.error ?? undefined,
  }
}
