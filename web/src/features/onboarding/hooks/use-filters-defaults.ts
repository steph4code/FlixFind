import { useQuery } from '@tanstack/react-query'
import { useMemo, useState } from 'react'
import { myFiltersQueryOptions } from '../api/queries'
import {
  resolveFiltersDefaults,
  type OfferedLimits,
  type SavedFilters,
} from '../filters-rules'
import { readFilters, useFiltersStore } from '../filters-store'

/**
 * Where the filters form starts: this session's answers, otherwise the account's saved defaults for
 * rating, votes and warnings (see `resolveFiltersDefaults`). The saved defaults are an ordinary cached
 * query, fetched only when this session has no answers of its own.
 */
export function useFiltersDefaults(offered: OfferedLimits) {
  // A snapshot, not a subscription: the form writes the store on every change.
  const [draft] = useState(() => ({
    values: readFilters(),
    touched: useFiltersStore.getState().touched,
  }))

  const saved = useQuery({
    ...myFiltersQueryOptions(),
    enabled: !draft.touched,
  })

  // Only a failed first load is an error; a later refetch that fails keeps the loaded data.
  const isError = !draft.touched && saved.isLoadingError
  const isPending = !draft.touched && !isError && saved.isPending

  const { ratings, votes } = offered
  const data = useMemo(
    () =>
      isPending || isError
        ? undefined
        : resolveFiltersDefaults({
            draft: draft.values,
            touched: draft.touched,
            saved: saved.data as SavedFilters | undefined,
            offered: { ratings, votes },
          }),
    [isPending, isError, draft, saved.data, ratings, votes],
  )

  return { isPending, isError, data, retry: () => void saved.refetch() }
}
