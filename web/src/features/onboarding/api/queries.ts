import { getTagsOptions } from '@/lib/api/generated/@tanstack/react-query.gen'

const MOOD_TAG_TYPE = 'mood'

/** The active mood tags, in the order the API says to show them. */
export const moodsQueryOptions = () => ({
  ...getTagsOptions({ query: { type: MOOD_TAG_TYPE } }),
  // Tags change rarely; avoid refetching on every mount.
  staleTime: 10 * 60 * 1000,
})
