/** Stable per search: the same text and country always give the same key. */
export const getSearchQueryKey = (text: string, country?: string) =>
  ['search', text.trim(), country ?? null] as const
