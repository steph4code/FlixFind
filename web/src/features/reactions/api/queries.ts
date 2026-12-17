import {
  getMyFavoritesOptions,
  getMyReactionsOptions,
} from '@/lib/api/generated/@tanstack/react-query.gen'

/** Everything the signed-in person has reacted to, newest first. */
export const myReactionsQueryOptions = () => getMyReactionsOptions()

/** The titles the signed-in person marked as favorites, ready to show. */
export const myFavoritesQueryOptions = () => getMyFavoritesOptions()
