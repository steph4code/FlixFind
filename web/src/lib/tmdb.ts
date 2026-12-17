const IMAGE_BASE = 'https://image.tmdb.org/t/p'

/** The full address of a TMDB poster from the path the API returns, or undefined when the title has none. */
export function posterUrl(
  path: string | null | undefined,
  size: 'w185' | 'w342' | 'w500' = 'w342',
): string | undefined {
  return path ? `${IMAGE_BASE}/${size}${path}` : undefined
}
