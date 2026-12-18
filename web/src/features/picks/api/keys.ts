import type { SearchFilters } from '../search-filters'

/** Stable per search: the same text, country and filters always give the same key. */
export const getSearchQueryKey = (
  text: string,
  country: string | undefined,
  filters: SearchFilters,
) => ['search', text.trim(), country ?? null, filters] as const
