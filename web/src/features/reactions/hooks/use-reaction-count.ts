import { useQuery } from '@tanstack/react-query'
import { myReactionsQueryOptions } from '../api/queries'

/** How many titles the person has reacted to, for a "5 rated so far" line. */
export function useReactionCount() {
  return useQuery({
    ...myReactionsQueryOptions(),
    select: (data) => data.reactions.length,
  }).data
}
