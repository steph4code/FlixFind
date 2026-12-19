import {
  getFeaturedPairingsOptions,
  getPairingsOptions,
} from '@/lib/api/generated/@tanstack/react-query.gen'

/** The curated "if you like this, try that" pairs, with where each suggestion streams for the signed-in person. */
export const pairingsQueryOptions = () => getPairingsOptions()

/**
 * The same pairs for a visitor who is not signed in: nothing is left out. Streaming services are listed for the
 * given country only (a visitor has no saved home country); without one, none are.
 */
export const featuredPairingsQueryOptions = (country?: string) =>
  getFeaturedPairingsOptions({ query: { country } })
