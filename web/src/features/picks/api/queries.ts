import { infiniteQueryOptions } from '@tanstack/react-query'
import { getMyWatchlistOptions } from '@/lib/api/generated/@tanstack/react-query.gen'
import { searchTitles } from '@/lib/api/generated/sdk.gen'
import type { SearchFilters } from '../search-filters'
import { getSearchQueryKey } from './keys'

/** The ids of the titles the signed-in person saved to watch later, newest first. */
export const myWatchlistQueryOptions = () => getMyWatchlistOptions()

/**
 * One search, read a page at a time. The key holds the text, country and filters, so the same search keeps its pages
 * while the person moves around, a changed filter starts a new search, and the API's `hasMore` decides whether
 * another page exists. The generated helper for this endpoint is a mutation, so this wraps the generated SDK call directly.
 */
export const searchInfiniteQueryOptions = (
  text: string,
  country: string | undefined,
  filters: SearchFilters,
  /** What the person typed themselves, so the API can weigh it above their moods. */
  notes = '',
) =>
  infiniteQueryOptions({
    queryKey: getSearchQueryKey(text, country, filters, notes),
    initialPageParam: 1,
    queryFn: async ({ pageParam, signal }) => {
      const { data } = await searchTitles({
        body: {
          text,
          country: country ?? null,
          page: pageParam,
          kind: filters.kind ?? null,
          youngestViewer: filters.youngestViewer ?? null,
          minEpisodes: filters.minEpisodes ?? null,
          subtitles: filters.subtitles,
          notes: notes.trim() || null,
        },
        signal,
        throwOnError: true,
      })
      return data
    },
    getNextPageParam: (last) =>
      last.hasMore ? Number(last.page) + 1 : undefined,
    // A search costs a model call on the server, so a finished one is kept for the visit.
    staleTime: Infinity,
    enabled: text.trim().length > 0,
  })
