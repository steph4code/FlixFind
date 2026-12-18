import { ANY, type FiltersValues } from '../onboarding'
import type { TonightAnswers } from './tonight-store'

/** The age band sent when kids are watching but no age was given: the strictest one. */
export const STRICTEST_AGE_BAND = 'under-7'

/**
 * The hard filters sent with each search, as the API's request fields. The chips are built from this same value,
 * so a chip shows only when its filter is really sent.
 */
export type SearchFilters = {
  /** Only shows or only films. Left out for either. */
  kind?: 'tv' | 'movie'
  /** Age band slug of the youngest viewer. Left out when no kids are watching. */
  youngestViewer?: string
  /** Fewest episodes for a series. Left out for no limit, and for films. */
  minEpisodes?: number
  /** This search's subtitles choice, which wins over the saved one. */
  subtitles: 'any' | 'english'
}

type Input = {
  tonight: TonightAnswers
  filters: FiltersValues
  subtitles: SearchFilters['subtitles']
}

/**
 * Works out what to send. Kind: tonight's answer, else the filters'. Kids: when they are watching tonight or in the
 * filters, the chosen age band, or the strictest band when none was chosen: missing data must never let adult titles
 * through. Minimum episodes: only for shows.
 */
export function buildSearchFilters({
  tonight,
  filters,
  subtitles,
}: Input): SearchFilters {
  const kind = [tonight.kind, filters.kind].find((value) => value !== 'either')
  const kidsWatching =
    tonight.viewer === 'kids' || filters.viewers.includes('kids')

  const result: SearchFilters = { subtitles }
  if (kind === 'tv' || kind === 'movie') result.kind = kind
  if (kidsWatching) {
    result.youngestViewer = filters.youngestViewer || STRICTEST_AGE_BAND
  }
  if (filters.minEpisodes !== ANY && kind !== 'movie') {
    result.minEpisodes = Number(filters.minEpisodes)
  }
  return result
}
