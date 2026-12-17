import { useCallback, useEffect, useRef, useState } from 'react'
import type { WatchlistTitleDto } from '@/lib/api/generated/types.gen'

/** How long "Removed. Undo" stays before the row goes away. */
export const UNDO_MS = 6000

/**
 * Why a row is still on screen after its title left the list: asking how it was, offering undo, or waiting for
 * the list to bring a restored title back.
 */
export type ExitReason = 'watched' | 'removed' | 'restoring'

type Exit = { item: WatchlistTitleDto; reason: ExitReason }
export type Exits = ReadonlyMap<string, Exit>

const idOf = (item: WatchlistTitleDto) => String(item.titleId)

/** The saved titles plus the ones still on screen. Sort and filter the result as usual and each keeps its place. */
export function withExiting(saved: readonly WatchlistTitleDto[], exits: Exits) {
  const present = new Set(saved.map(idOf))
  const staying = [...exits.values()]
    .map(({ item }) => item)
    .filter((item) => !present.has(idOf(item)))
  return staying.length === 0 ? saved : [...saved, ...staying]
}

/**
 * Keeps a row on screen for a moment after the person takes its title off the watchlist, so it can ask "How was
 * it?" or offer "Undo". The list itself has already lost the title; only the screen lingers.
 */
export function useExitingRows(
  saved: readonly WatchlistTitleDto[] | undefined,
  /** Puts a removed title back. */
  onRestore: (item: WatchlistTitleDto) => void,
) {
  const [stored, setExits] = useState<Exits>(new Map())
  const timers = useRef(new Map<string, ReturnType<typeof setTimeout>>())

  const clearTimer = (id: string) => {
    clearTimeout(timers.current.get(id))
    timers.current.delete(id)
  }

  const dismiss = useCallback((titleId: number | string) => {
    const id = String(titleId)
    clearTimeout(timers.current.get(id))
    timers.current.delete(id)
    setExits((previous) => {
      if (!previous.has(id)) return previous
      const next = new Map(previous)
      next.delete(id)
      return next
    })
  }, [])

  const leave = (
    item: WatchlistTitleDto,
    reason: Exclude<ExitReason, 'restoring'>,
  ) => {
    const id = idOf(item)
    clearTimer(id)
    setExits((previous) => new Map(previous).set(id, { item, reason }))
    if (reason === 'removed') {
      timers.current.set(
        id,
        setTimeout(() => dismiss(id), UNDO_MS),
      )
    }
  }

  const undo = (titleId: number | string) => {
    const id = String(titleId)
    const exit = exits.get(id)
    if (!exit) return
    clearTimer(id)
    setExits((previous) =>
      new Map(previous).set(id, { item: exit.item, reason: 'restoring' }),
    )
    onRestore(exit.item)
  }

  // A restored title is done lingering once the list has it again.
  const back = new Set((saved ?? []).map(idOf))
  const exits: Exits = new Map(
    [...stored].filter(
      ([id, { reason }]) => !(reason === 'restoring' && back.has(id)),
    ),
  )

  useEffect(() => {
    const pending = timers.current
    return () => pending.forEach((timer) => clearTimeout(timer))
  }, [])

  return {
    exits,
    /** How a title's row should look: undefined for a normal one. */
    exitOf: (titleId: number | string) => {
      const reason = exits.get(String(titleId))?.reason
      return reason === 'restoring' ? undefined : reason
    },
    leave,
    undo,
    dismiss,
  }
}
