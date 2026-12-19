import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { authErrorKey } from '@/lib/auth/errors'
import { rememberReturnTo } from '@/lib/auth/redirect'
import { signInWithSocial, type SocialProvider } from '@/lib/auth/social'

/**
 * Start a sign-in with a provider such as Google. The person leaves the site for the provider, so
 * only a failure comes back here. `onAlreadySignedIn` runs when a session already exists (for
 * example from an earlier visit), so the page can carry on instead of showing an error.
 * `returnTo` is where /auth/callback sends the person afterwards; without it they go on to the
 * next onboarding step.
 */
export function useSocialSignIn(
  onAlreadySignedIn: () => void,
  returnTo?: string,
) {
  const { t } = useTranslation()
  const [error, setError] = useState<string>()

  const start = (provider: SocialProvider) => {
    setError(undefined)
    rememberReturnTo(returnTo)
    signInWithSocial(provider).catch((cause: unknown) => {
      if (
        cause instanceof Error &&
        cause.name === 'UserAlreadyAuthenticatedException'
      ) {
        onAlreadySignedIn()
        return
      }
      setError(t(authErrorKey(cause)))
    })
  }

  return { start, error }
}
