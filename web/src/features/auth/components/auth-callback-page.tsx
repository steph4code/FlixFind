import { useEffect, useState } from 'react'
import { useNavigate } from '@tanstack/react-router'
import { getCurrentUser } from 'aws-amplify/auth'
import { Hub } from 'aws-amplify/utils'
import { useTranslation } from 'react-i18next'
import { Link } from '@/components/link'
import { takeReturnTo } from '@/lib/auth/redirect'

const NEXT_STEP = '/onboarding/where-you-watch'

/** Where Cognito sends people back after Google. Amplify finishes the sign-in; we wait, then move on. */
export function AuthCallbackPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  // Google or Cognito can send the person back with ?error=... (for example, they cancelled).
  const [failed, setFailed] = useState(() =>
    new URLSearchParams(window.location.search).has('error'),
  )

  useEffect(() => {
    if (failed) return
    let done = false
    const finish = () => {
      if (done) return
      done = true
      // Signing in from the sign-in page goes back to where the person was headed; sign-up carries on.
      void navigate({ to: takeReturnTo() ?? NEXT_STEP, replace: true })
    }

    const stop = Hub.listen('auth', ({ payload }) => {
      if (
        payload.event === 'signedIn' ||
        payload.event === 'signInWithRedirect'
      )
        finish()
      if (payload.event === 'signInWithRedirect_failure') setFailed(true)
    })
    // Sign-in may already have finished before this page was listening.
    getCurrentUser().then(finish, () => {})

    return stop
  }, [failed, navigate])

  if (failed) {
    return (
      <main className="mx-auto flex max-w-md flex-col gap-4 px-6 py-16">
        <h1 className="text-3xl font-extrabold text-white">
          {t('auth.callback.errorTitle')}
        </h1>
        <p role="alert" className="text-haze">
          {t('auth.callback.errorBody')}
        </p>
        <Link
          to="/onboarding/account"
          className="inline-flex min-h-touch items-center"
        >
          {t('auth.callback.back')}
        </Link>
      </main>
    )
  }

  return (
    <main className="mx-auto max-w-md px-6 py-16">
      <p role="status" className="text-lg text-haze">
        {t('auth.callback.signingIn')}
      </p>
    </main>
  )
}
