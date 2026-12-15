import { useQuery, useQueryClient } from '@tanstack/react-query'
import { guessCountry } from '../country-guess'
import {
  accountQueryOptions,
  countriesQueryOptions,
  myServicesQueryOptions,
  servicesQueryOptions,
} from '../api/queries'
import { useWhereStore } from '../where-store'

export type WhereDefaults = {
  homeCountry: string | null
  serviceIds: number[]
  /** True when the country is our guess from the browser. */
  guessed: boolean
}

const EMPTY: WhereDefaults = {
  homeCountry: null,
  serviceIds: [],
  guessed: false,
}

/**
 * Where the form starts. In order: this session's draft, the saved account, then a guess from the
 * browser languages (only if that country is known and has at least one service).
 */
export function useWhereDefaults() {
  const queryClient = useQueryClient()

  return useQuery({
    queryKey: ['onboarding', 'where-defaults'],
    // Work out the starting values once per visit, not every time the window gets focus.
    staleTime: Infinity,
    gcTime: 0,
    retry: false,
    queryFn: async (): Promise<WhereDefaults> => {
      const draft = useWhereStore.getState()
      if (draft.homeCountry) {
        return {
          homeCountry: draft.homeCountry,
          serviceIds: draft.serviceIds,
          guessed: draft.countryGuessed,
        }
      }

      // Signed in by now (the route guard checks). A new account answers with no country and no
      // services, not an error, so a failure here is real and is left to reject.
      const [account, mine] = await Promise.all([
        queryClient.fetchQuery(accountQueryOptions()),
        queryClient.fetchQuery(myServicesQueryOptions()),
      ])
      if (account.homeCountry) {
        return {
          homeCountry: account.homeCountry,
          serviceIds: mine.serviceIds.map(Number),
          guessed: false,
        }
      }

      try {
        const countries = await queryClient.fetchQuery(countriesQueryOptions())
        const guess = guessCountry(
          navigator.languages,
          new Set(countries.map((country) => country.code)),
        )
        if (guess) {
          const services = await queryClient.fetchQuery(
            servicesQueryOptions(guess),
          )
          if (services.length > 0) {
            return { homeCountry: guess, serviceIds: [], guessed: true }
          }
        }
      } catch {
        // No guess; the person chooses.
      }
      return EMPTY
    },
  })
}
