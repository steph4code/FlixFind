import { useEffect, useState } from 'react'

/** How many titles appear at a time. */
export const PAGE_STEP = 10

type Options<T> = {
  /** Every title fetched so far, in order. */
  items: T[]
  hasNextPage: boolean
  isFetchingNextPage: boolean
  fetchNextPage: () => void
  /** A new value (the search text, say) starts over at the first ten. */
  resetKey?: string
}

/**
 * Shows the fetched titles ten at a time. Asking for more raises the count; when the count passes what has been
 * fetched and the API has another page, that page is fetched, and the new titles appear as soon as they arrive.
 */
export function useVisibleCount<T>({
  items,
  hasNextPage,
  isFetchingNextPage,
  fetchNextPage,
  resetKey = '',
}: Options<T>) {
  const [state, setState] = useState({ resetKey, count: PAGE_STEP })
  const count = state.resetKey === resetKey ? state.count : PAGE_STEP

  const needsMore = count > items.length && hasNextPage && !isFetchingNextPage
  useEffect(() => {
    if (needsMore) fetchNextPage()
  }, [needsMore, fetchNextPage])

  return {
    visible: items.slice(0, count),
    canShowMore: count < items.length || hasNextPage,
    isFetchingMore: count > items.length && isFetchingNextPage,
    showMore: () => setState({ resetKey, count: count + PAGE_STEP }),
  }
}
