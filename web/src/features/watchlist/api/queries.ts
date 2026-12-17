import {
  getMyWatchlistOptions,
  getMyWatchlistTitlesOptions,
} from '@/lib/api/generated/@tanstack/react-query.gen'

/** The ids of the titles the signed-in person saved to watch later, newest first. */
export const myWatchlistQueryOptions = () => getMyWatchlistOptions()

/** The saved titles as cards, with when and where from each was saved, newest first. */
export const watchlistTitlesQueryOptions = () => getMyWatchlistTitlesOptions()
