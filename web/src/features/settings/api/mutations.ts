import { useMutation, useQueryClient } from '@tanstack/react-query'
import { deleteUser, signOut, updatePassword } from 'aws-amplify/auth'
import {
  deleteAccount,
  saveMyFilters,
  saveRecommendationSettings,
} from '@/lib/api/generated'
import {
  getMyFiltersQueryKey,
  getRecommendationSettingsQueryKey,
} from '@/lib/api/generated/@tanstack/react-query.gen'
import type {
  MyFiltersDto,
  RecommendationSettingsDto,
} from '@/lib/api/generated/types.gen'
import {
  filtersToRequest,
  savedToFilters,
  type FilterDefaults,
} from '../../onboarding'

/** Each section's saves share a scope, so they reach the server one at a time and the last value wins. */
export const settingsSave = (section: string) => ({
  mutationKey: ['settings', section],
  scope: { id: `settings-${section}` },
})

/**
 * Save some of the recommendation settings. The API replaces all four at once, so the changed ones
 * are merged into the settings as they are when this save runs (after any save ahead of it in the
 * scope), and the other fields are sent unchanged.
 */
export function useSaveRecommendationSettings() {
  const queryClient = useQueryClient()
  const key = getRecommendationSettingsQueryKey()
  return useMutation({
    ...settingsSave('recommendation'),
    mutationFn: async (patch: Partial<RecommendationSettingsDto>) => {
      const current = queryClient.getQueryData<RecommendationSettingsDto>(key)
      if (!current) throw new Error('Recommendation settings are not loaded')
      const { data } = await saveRecommendationSettings({
        body: { ...current, ...patch },
        throwOnError: true,
      })
      return data
    },
    onSuccess: (data) => queryClient.setQueryData(key, data),
  })
}

/**
 * Save some of the default filters. The API replaces all three fields at once, so the changed ones
 * are merged into the filters as they are when this save runs, and the others are sent unchanged.
 * Ratings and content warnings both use it, so they can never overwrite each other.
 */
export function useSaveFilterSettings() {
  const queryClient = useQueryClient()
  const key = getMyFiltersQueryKey()
  return useMutation({
    ...settingsSave('filters'),
    mutationFn: async (patch: Partial<FilterDefaults>) => {
      const current = queryClient.getQueryData<MyFiltersDto>(key)
      if (!current) throw new Error('Filters are not loaded')
      const { data } = await saveMyFilters({
        body: filtersToRequest({ ...savedToFilters(current), ...patch }),
        throwOnError: true,
      })
      return data
    },
    onSuccess: (data) => queryClient.setQueryData(key, data),
  })
}

/** Change the signed-in person's password. Cognito checks the current one and the password policy. */
export function useChangePassword() {
  return useMutation({
    mutationFn: ({
      currentPassword,
      newPassword,
    }: {
      currentPassword: string
      newPassword: string
    }) => updatePassword({ oldPassword: currentPassword, newPassword }),
  })
}

/**
 * Delete the account: first the API deletes the data (if that fails nothing else runs, so the person
 * can retry). Then Cognito deletes the sign-in. If that second step fails the data is already gone,
 * so we sign out instead and report success; a fresh profile is created at the next sign-in.
 */
export function useDeleteAccount() {
  return useMutation({
    mutationFn: async () => {
      await deleteAccount({ throwOnError: true })
      try {
        await deleteUser()
      } catch {
        try {
          await signOut()
        } catch {
          // The data is gone either way, and the page is about to leave.
        }
      }
    },
  })
}
