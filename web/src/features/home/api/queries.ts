import { getPairingsOptions } from '@/lib/api/generated/@tanstack/react-query.gen'

/** The curated "if you like this, try that" pairs, with where each suggestion streams for the signed-in person. */
export const pairingsQueryOptions = () => getPairingsOptions()
