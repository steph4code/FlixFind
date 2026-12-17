import { keepPreviousData } from '@tanstack/react-query'
import {
  getTasteSuggestionsOptions,
  lookupTitlesOptions,
} from '@/lib/api/generated/@tanstack/react-query.gen'

/** Well-known titles to rate. The same set for everyone for about an hour, so it is worth keeping. */
export const tasteSuggestionsQueryOptions = () => ({
  ...getTasteSuggestionsOptions(),
  staleTime: 10 * 60 * 1000,
})

/** Titles whose name contains the text. Keeps the last matches on screen while the next ones load. */
export const titleLookupQueryOptions = (text: string) => ({
  ...lookupTitlesOptions({ query: { q: text, limit: 5 } }),
  placeholderData: keepPreviousData,
})
