import { useQuery } from '@tanstack/react-query'
import { myFiltersQueryOptions } from '../api/queries'
import { resolveFiltersDefaults, type SavedFilters } from '../filters-rules'
import { useFiltersStore } from '../filters-store'
import type { FiltersValues } from '../schemas'

/**
 * The filters in force now: this session's answers, otherwise the account's saved defaults, otherwise none.
 * Unlike the form's `useFiltersDefaults`, it follows the store, so it changes when the answers do.
 */
export function useActiveFilters(): FiltersValues {
  const kind = useFiltersStore((s) => s.kind)
  const viewers = useFiltersStore((s) => s.viewers)
  const youngestViewer = useFiltersStore((s) => s.youngestViewer)
  const minRating = useFiltersStore((s) => s.minRating)
  const minVotes = useFiltersStore((s) => s.minVotes)
  const minEpisodes = useFiltersStore((s) => s.minEpisodes)
  const leaveOut = useFiltersStore((s) => s.leaveOut)
  const touched = useFiltersStore((s) => s.touched)
  const saved = useQuery({ ...myFiltersQueryOptions(), enabled: !touched })

  return resolveFiltersDefaults({
    draft: {
      kind,
      viewers,
      youngestViewer,
      minRating,
      minVotes,
      minEpisodes,
      leaveOut,
    },
    touched,
    saved: saved.data as SavedFilters | undefined,
  })
}
