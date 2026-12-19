import type { SearchFilters } from '../search-filters'

/** Stable per search: the same text, country, filters and notes always give the same key. */
export const getSearchQueryKey = (
  text: string,
  country: string | undefined,
  filters: SearchFilters,
  notes = '',
) => ['search', text.trim(), country ?? null, filters, notes.trim()] as const
