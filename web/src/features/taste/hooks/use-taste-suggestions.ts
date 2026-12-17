import { useQuery } from '@tanstack/react-query'
import { tasteSuggestionsQueryOptions } from '../api/queries'

/** The well-known titles offered for rating. */
export function useTasteSuggestions() {
  return useQuery(tasteSuggestionsQueryOptions())
}
