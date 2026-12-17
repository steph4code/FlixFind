import { act, renderHook } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { makeSaved } from '../test-utils'
import { sortWatchlist } from '../watchlist-filters'
import { UNDO_MS, useExitingRows, withExiting } from './use-exiting-rows'

const a = makeSaved(1)
const b = makeSaved(2)
const c = makeSaved(3)

beforeEach(() => vi.useFakeTimers())
afterEach(() => vi.useRealTimers())

describe('withExiting', () => {
  it('puts a lingering title back in its place once sorted', () => {
    const exits = new Map([['2', { item: b, reason: 'removed' as const }]])
    const shown = sortWatchlist(withExiting([a, c], exits), 'recent')
    expect(shown.map((item) => item.titleId)).toEqual([3, 2, 1])
  })

  it('does not list a title twice when the list still has it', () => {
    const exits = new Map([['2', { item: b, reason: 'watched' as const }]])
    expect(withExiting([a, b], exits)).toEqual([a, b])
  })
})

describe('useExitingRows', () => {
  it('lets a removed row go after the undo time', () => {
    const { result } = renderHook(() => useExitingRows([a], vi.fn()))
    act(() => result.current.leave(b, 'removed'))
    expect(result.current.exitOf(2)).toBe('removed')

    act(() => {
      vi.advanceTimersByTime(UNDO_MS)
    })
    expect(result.current.exitOf(2)).toBeUndefined()
    expect(result.current.exits.size).toBe(0)
  })

  it('keeps a watched row until it is dismissed', () => {
    const { result } = renderHook(() => useExitingRows([a], vi.fn()))
    act(() => result.current.leave(b, 'watched'))
    act(() => {
      vi.advanceTimersByTime(UNDO_MS * 5)
    })
    expect(result.current.exitOf(2)).toBe('watched')

    act(() => result.current.dismiss(2))
    expect(result.current.exitOf(2)).toBeUndefined()
  })

  it('restores the title, cancels the timer, and drops the row once the list has it again', () => {
    const onRestore = vi.fn()
    const { result, rerender } = renderHook(
      ({ saved }) => useExitingRows(saved, onRestore),
      { initialProps: { saved: [a] } },
    )
    act(() => result.current.leave(b, 'removed'))
    act(() => result.current.undo(2))

    expect(onRestore).toHaveBeenCalledWith(b)
    // It shows as a normal row while the list catches up.
    expect(result.current.exitOf(2)).toBeUndefined()
    expect(result.current.exits.size).toBe(1)

    act(() => {
      vi.advanceTimersByTime(UNDO_MS)
    })
    expect(result.current.exits.size).toBe(1)

    rerender({ saved: [a, b] })
    expect(result.current.exits.size).toBe(0)
  })
})
