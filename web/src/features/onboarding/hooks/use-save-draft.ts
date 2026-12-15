import { useCallback, useEffect, useRef } from 'react'
import { useNavigate } from '@tanstack/react-router'
import { getAccessToken } from '@/lib/auth/token'
import { useSavePreferences } from '../api/mutations'
import { draftToPreferences } from '../draft'
import { useOnboardingStore } from '../store'

/**
 * Saves the onboarding draft to the person's account once, when they first land in onboarding signed in.
 * Both sign-in paths (email code and Google) end here, so there is one code path.
 *
 * The local draft is kept either way: later steps still use it, and a failed save must not lose it.
 * Without a session (signed out or expired) the person goes back to sign up instead of seeing an error.
 */
export function useSaveDraft() {
  const navigate = useNavigate()
  const save = useSavePreferences()
  const { mutate } = save
  const started = useRef(false)

  const run = useCallback(async () => {
    if (!(await getAccessToken())) {
      void navigate({ to: '/onboarding/account', replace: true })
      return
    }
    mutate({ body: draftToPreferences(useOnboardingStore.getState().draft) })
  }, [mutate, navigate])

  useEffect(() => {
    if (started.current) return
    started.current = true
    // Nothing to save when they got here without answering the first step.
    if (useOnboardingStore.getState().draft.moods.length === 0) return
    void run()
  }, [run])

  return { isPending: save.isPending, isError: save.isError, retry: run }
}
