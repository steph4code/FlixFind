import { useCallback, useEffect, useRef, useState } from 'react'
import { useSaveStatusStore, type SaveStatus } from '../store'

/** How long a slider drag waits for the next change before it saves. */
export const DEBOUNCE_MS = 600

type Handlers = { onSuccess: () => void; onError: () => void }

type UseAutosaveOptions<T> = {
  /** Which section this is, so the header can show the latest status of all of them. */
  section: string
  /** What the person sees now. */
  values: T
  /** What the server has now. A change back to this, with nothing in flight, saves nothing. */
  saved?: T
  /** Sends the values. Wire it to a mutation that has a `scope`, so a section's saves run in order. */
  save: (values: T, handlers: Handlers) => void
  /** How long to wait after a change before saving. 0 (the default) saves at once. */
  debounceMs?: (previous: T, next: T) => number
  isEqual?: (a: T, b: T) => boolean
}

const jsonEqual = <T>(a: T, b: T) => JSON.stringify(a) === JSON.stringify(b)

/**
 * Saves a section's values when they change. The first render saves nothing, and neither does a
 * value that matches what was last sent. A failed save keeps the person's value on screen; `retry`
 * resends it. Leaving the page sends anything still waiting out its debounce.
 */
export function useAutosave<T>({
  section,
  values,
  saved,
  save,
  debounceMs = () => 0,
  isEqual = jsonEqual,
}: UseAutosaveOptions<T>): { status: SaveStatus; retry: () => void } {
  const [status, setStatus] = useState<SaveStatus>('idle')
  const report = useSaveStatusStore((state) => state.report)
  const clear = useSaveStatusStore((state) => state.clear)

  // The latest of everything, for callbacks that run later.
  const latest = useRef({ values, save, isEqual, debounceMs })
  useEffect(() => {
    latest.current = { values, save, isEqual, debounceMs }
  })

  const seen = useRef(values)
  const sent = useRef(saved ?? values)
  const confirmed = useRef(saved ?? values)
  const requestId = useRef(0)
  const timer = useRef<ReturnType<typeof setTimeout> | undefined>(undefined)
  const pending = useRef(false)
  const mounted = useRef(true)

  const send = useCallback((next: T) => {
    window.clearTimeout(timer.current)
    pending.current = false
    sent.current = next
    const id = ++requestId.current
    if (mounted.current) setStatus('saving')
    latest.current.save(next, {
      onSuccess: () => {
        confirmed.current = next
        if (id === requestId.current && mounted.current) setStatus('saved')
      },
      onError: () => {
        // Only the newest request decides the status: an older failure was already replaced.
        if (id !== requestId.current) return
        sent.current = confirmed.current
        if (mounted.current) setStatus('error')
      },
    })
  }, [])

  useEffect(() => {
    const previous = seen.current
    if (latest.current.isEqual(values, previous)) return
    seen.current = values

    if (latest.current.isEqual(values, sent.current)) {
      // Changed back to what is already saved: nothing to send, and an old error no longer applies.
      window.clearTimeout(timer.current)
      pending.current = false
      setStatus((current) => (current === 'error' ? 'idle' : current))
      return
    }

    window.clearTimeout(timer.current)
    const delay = latest.current.debounceMs(previous, values)
    if (delay <= 0) {
      send(values)
      return
    }
    pending.current = true
    timer.current = setTimeout(() => send(latest.current.values), delay)
  }, [values, send])

  const retry = useCallback(() => send(latest.current.values), [send])

  useEffect(() => {
    report(section, status, retry)
  }, [section, status, retry, report])

  useEffect(() => {
    mounted.current = true
    return () => {
      mounted.current = false
      window.clearTimeout(timer.current)
      // Don't lose a change that was still waiting out its debounce.
      if (pending.current) send(latest.current.values)
      clear(section)
    }
  }, [section, send, clear])

  return { status, retry }
}
