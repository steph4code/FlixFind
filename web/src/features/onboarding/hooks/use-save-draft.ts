import { useCallback, useEffect, useRef } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { getAccessToken } from '@/lib/auth/token'
import { useSavePreferences } from '../api/mutations'
import { accountQueryOptions } from '../api/queries'
import { draftToPreferences } from '../draft'
import { useOnboardingStore } from '../store'
import { useWhereStore } from '../where-store'

/**
 * Saves the onboarding draft to the person's account once, when they first land in onboarding signed in.
 * Both sign-in paths (email code and Google) end here, so there is one code path.
 *
 * The local draft is kept either way: later steps still use it, and a failed save must not lose it.
 * Without a session (signed out or expired) the person goes back to sign up instead of seeing an error.
 */
export function useSaveDraft() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const save = useSavePreferences()
  const { mutate } = save
  const started = useRef(false)

  const run = useCallback(async () => {
    if (!(await getAccessToken())) {
      void navigate({ to: '/onboarding/account', replace: true })
      return
    }
    // The save replaces the whole profile, so keep the country the person already has.
    let homeCountry = useWhereStore.getState().homeCountry
    try {
      const account = await queryClient.fetchQuery(accountQueryOptions())
      homeCountry = account.homeCountry ?? homeCountry
    } catch {
      // Without the account we can only use this session's answer.
    }
    mutate({
      body: draftToPreferences(
        useOnboardingStore.getState().draft,
        homeCountry,
      ),
    })
  }, [mutate, navigate, queryClient])

  useEffect(() => {
    if (started.current) return
    started.current = true
    // Nothing to save when they got here without answering the first step.
    if (useOnboardingStore.getState().draft.moods.length === 0) return
    void run()
  }, [run])

  return { isPending: save.isPending, isError: save.isError, retry: run }
}
