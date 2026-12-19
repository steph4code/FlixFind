import { useInfiniteQuery } from '@tanstack/react-query'
import { searchInfiniteQueryOptions } from '../api/queries'
import type { SearchFilters } from '../search-filters'

/** One search read page by page, with every fetched title in order. Waits while the text is empty. */
export function useSearchPages(
  text: string,
  country: string | undefined,
  filters: SearchFilters,
  notes = '',
) {
  const query = useInfiniteQuery({
    ...searchInfiniteQueryOptions(text, country, filters, notes),
    select: (data) => ({
      titles: data.pages.flatMap((page) => page.titles),
      // What the first page understood the text to mean.
      intent: data.pages[0]?.intent,
      referenceTitles: data.pages[0]?.referenceTitles ?? [],
    }),
  })

  return {
    titles: query.data?.titles ?? [],
    intent: query.data?.intent,
    referenceTitles: query.data?.referenceTitles ?? [],
    isLoading: query.isPending && query.fetchStatus !== 'idle',
    isLoadError: query.isError,
    hasNextPage: query.hasNextPage,
    isFetchingNextPage: query.isFetchingNextPage,
    fetchNextPage: () => void query.fetchNextPage(),
    retry: () => void query.refetch(),
  }
}
