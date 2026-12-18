import { act, renderHook } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useSaveStatusStore } from '../store'
import { DEBOUNCE_MS, useAutosave } from './use-autosave'

type Handlers = { onSuccess: () => void; onError: () => void }

let calls: { values: string; handlers: Handlers }[]
const save = (values: string, handlers: Handlers) =>
  calls.push({ values, handlers })

function setup(initial = 'a', debounce = false) {
  return renderHook(
    ({ values }) =>
      useAutosave({
        section: 'test',
        values,
        save,
        debounceMs: debounce ? () => DEBOUNCE_MS : undefined,
      }),
    { initialProps: { values: initial } },
  )
}

beforeEach(() => {
  vi.useFakeTimers()
  calls = []
  useSaveStatusStore.setState({ sections: {}, counter: 0 })
})
afterEach(() => vi.useRealTimers())

describe('useAutosave', () => {
  it('saves nothing on the first render', () => {
    const { result } = setup()
    expect(calls).toEqual([])
    expect(result.current.status).toBe('idle')
  })

  it('saves a change at once and reports saving, then saved', () => {
    const { result, rerender } = setup()
    rerender({ values: 'b' })
    expect(calls.map((c) => c.values)).toEqual(['b'])
    expect(result.current.status).toBe('saving')
    act(() => calls[0].handlers.onSuccess())
    expect(result.current.status).toBe('saved')
  })

  it('waits out the debounce and sends only the last value', () => {
    const { rerender } = setup('a', true)
    rerender({ values: 'b' })
    rerender({ values: 'c' })
    act(() => void vi.advanceTimersByTime(DEBOUNCE_MS - 1))
    expect(calls).toEqual([])
    act(() => void vi.advanceTimersByTime(1))
    expect(calls.map((c) => c.values)).toEqual(['c'])
  })

  it('sends a change that is still waiting when the person leaves', () => {
    const { rerender, unmount } = setup('a', true)
    rerender({ values: 'b' })
    unmount()
    expect(calls.map((c) => c.values)).toEqual(['b'])
  })

  it('saves nothing when the value goes back to what is saved', () => {
    const { rerender } = setup('a', true)
    rerender({ values: 'b' })
    rerender({ values: 'a' })
    act(() => void vi.advanceTimersByTime(DEBOUNCE_MS * 2))
    expect(calls).toEqual([])
  })

  it('reports an error, then resends the current value on retry', () => {
    const { result, rerender } = setup()
    rerender({ values: 'b' })
    act(() => calls[0].handlers.onError())
    expect(result.current.status).toBe('error')
    act(() => result.current.retry())
    expect(calls.map((c) => c.values)).toEqual(['b', 'b'])
    act(() => calls[1].handlers.onSuccess())
    expect(result.current.status).toBe('saved')
  })

  it('lets only the newest request decide the status', () => {
    const { result, rerender } = setup()
    rerender({ values: 'b' })
    rerender({ values: 'c' })
    act(() => calls[0].handlers.onError())
    expect(result.current.status).toBe('saving')
    act(() => calls[1].handlers.onSuccess())
    expect(result.current.status).toBe('saved')
  })

  it('tells the page status store what happened', () => {
    const { rerender } = setup()
    rerender({ values: 'b' })
    expect(useSaveStatusStore.getState().sections.test.status).toBe('saving')
  })
})
