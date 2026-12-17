import type { ReactNode } from 'react'
import { LoadError } from '@/components/load-error'

type QueryFallbackText = {
  /** Shown while loading, already translated. */
  loading: string
  /** Shown when the load failed, already translated. */
  error: string
  onRetry: () => void
}

/**
 * What a form field shows in place of its control while its options load or fail to load.
 * Returns `undefined` once the query has succeeded: pass it as a field's `fallback`.
 */
export function queryFallback(
  query: { isPending: boolean; isError: boolean },
  { loading, error, onRetry }: QueryFallbackText,
): ReactNode {
  if (query.isError) return <LoadError message={error} onRetry={onRetry} />
  if (query.isPending) {
    return (
      <p className="text-sm text-haze" role="status">
        {loading}
      </p>
    )
  }
  return undefined
}
