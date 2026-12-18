import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  getAccountQueryKey,
  getMyFiltersQueryKey,
  getMyServicesQueryKey,
  saveMyFiltersMutation,
  savePreferencesMutation,
  saveMyServicesMutation,
} from '@/lib/api/generated/@tanstack/react-query.gen'

/** Save the onboarding draft to the signed-in person's account. Replaces what was saved before, so repeating it is safe. */
export function useSavePreferences() {
  return useMutation(savePreferencesMutation())
}

/** Extra mutation options, such as a `scope` so that a section's saves run one at a time. */
type SaveOptions = { mutationKey?: readonly unknown[]; scope?: { id: string } }

/** Save the home country and streaming services. Replaces what was saved before, so repeating it is safe. */
export function useSaveServices(options: SaveOptions = {}) {
  const queryClient = useQueryClient()
  return useMutation({
    ...saveMyServicesMutation(),
    ...options,
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: getMyServicesQueryKey() }),
        queryClient.invalidateQueries({ queryKey: getAccountQueryKey() }),
      ])
    },
  })
}

/** Save the default rating, votes and content warnings. Replaces what was saved before, so repeating it is safe. */
export function useSaveFilters() {
  const queryClient = useQueryClient()
  return useMutation({
    ...saveMyFiltersMutation(),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: getMyFiltersQueryKey() }),
  })
}
