import { useQuery } from '@tanstack/react-query'
import { titleLookupQueryOptions } from '../api/queries'
import { useDebouncedValue } from './use-debounced-value'

export const MIN_LOOKUP_LENGTH = 2
const LOOKUP_DELAY_MS = 250

/** Titles matching what the person is typing. Waits a moment after the last key, and for at least two characters. */
export function useTitleLookup(text: string) {
  const typed = text.trim()
  const settled = useDebouncedValue(typed, LOOKUP_DELAY_MS)
  const enabled = settled.length >= MIN_LOOKUP_LENGTH

  const query = useQuery({
    ...titleLookupQueryOptions(settled),
    enabled,
  })

  return {
    /** Empty until there is something to look up. */
    titles:
      enabled && typed.length >= MIN_LOOKUP_LENGTH ? (query.data ?? []) : [],
    /** True from the first key until the matches for it arrive. */
    isLoading:
      typed.length >= MIN_LOOKUP_LENGTH &&
      (typed !== settled || query.isFetching),
    isError: query.isError,
  }
}
