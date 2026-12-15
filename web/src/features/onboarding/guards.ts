import { redirect } from '@tanstack/react-router'
import { getAccessToken } from '@/lib/auth/token'
import { useOnboardingStore } from './store'

/**
 * Route guard for the onboarding steps that come after sign-up. The homepage is the only way in,
 * so a visit without answers starts over there; a visit without a session goes back to the account step.
 * People who are partway through keep their place: the draft survives a refresh and so does the sign-in.
 */
export async function requireOnboardingSession() {
  if (useOnboardingStore.getState().draft.moods.length === 0) {
    throw redirect({ to: '/', replace: true })
  }
  if (!(await getAccessToken())) {
    throw redirect({ to: '/onboarding/account', replace: true })
  }
}
