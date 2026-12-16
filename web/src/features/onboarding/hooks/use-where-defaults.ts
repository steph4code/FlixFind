import { useQuery } from '@tanstack/react-query'
import { useMemo, useState } from 'react'
import {
  accountQueryOptions,
  countriesQueryOptions,
  myServicesQueryOptions,
  servicesQueryOptions,
} from '../api/queries'
import { guessCountry } from '../country-guess'
import { resolveWhereDefaults, type WhereDefaults } from '../where-defaults'
import { useWhereStore } from '../where-store'

export type { WhereDefaults }

/**
 * Where the form starts: this session's draft, then the saved account, then a guess from the browser
 * languages (see `resolveWhereDefaults`). Each piece is an ordinary cached query, and only the ones
 * the earlier rules didn't already settle are fetched.
 */
export function useWhereDefaults() {
  // A snapshot, not a subscription: the form writes the draft on every change.
  const [draft] = useState(() => useWhereStore.getState())
  const hasDraft = Boolean(draft.homeCountry)

  // Signed in by now (the route guard checks). A new account answers with no country and no
  // services, not an error, so a failure here is real.
  const account = useQuery({ ...accountQueryOptions(), enabled: !hasDraft })
  const myServices = useQuery({
    ...myServicesQueryOptions(),
    enabled: !hasDraft,
  })

  // Only guess for an account with no saved country. A failure here just means "no guess".
  // Checks for data, not isSuccess: a failed background refetch keeps the data but sets isError.
  const needsGuess = account.data !== undefined && !account.data.homeCountry
  const countries = useQuery({
    ...countriesQueryOptions(),
    enabled: needsGuess,
  })
  // The countries may already be cached (the form loads them), so only guess when it is needed.
  const guess = useMemo(
    () =>
      needsGuess && countries.data
        ? guessCountry(
            navigator.languages,
            new Set(countries.data.map((country) => country.code)),
          )
        : null,
    [needsGuess, countries.data],
  )
  const guessServices = useQuery(servicesQueryOptions(guess))

  // Only a failed first load is an error. A later refetch that fails keeps the loaded data, so the
  // form stays on screen instead of being swapped for the error.
  const isError =
    !hasDraft && (account.isLoadingError || myServices.isLoadingError)
  const isPending =
    !hasDraft &&
    !isError &&
    (account.isPending ||
      myServices.isPending ||
      (needsGuess && countries.isPending) ||
      (guess !== null && guessServices.isPending && !guessServices.isError))

  const data = useMemo<WhereDefaults | undefined>(
    () =>
      isPending || isError
        ? undefined
        : resolveWhereDefaults({
            draft,
            account: account.data,
            myServices: myServices.data,
            guess,
            guessHasServices: (guessServices.data?.length ?? 0) > 0,
          }),
    [
      isPending,
      isError,
      draft,
      account.data,
      myServices.data,
      guess,
      guessServices.data,
    ],
  )

  return {
    isPending,
    isError,
    data,
    retry: () => {
      if (account.isLoadingError) void account.refetch()
      if (myServices.isLoadingError) void myServices.refetch()
    },
  }
}
