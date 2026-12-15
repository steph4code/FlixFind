import { useState } from 'react'
import { Navigate, useNavigate } from '@tanstack/react-router'
import { ChevronLeft } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardContent } from '@/components/card'
import { Link } from '@/components/link'
import { authErrorKey } from '@/lib/auth/errors'
import { signInWithSocial } from '@/lib/auth/social'
import { useCurrentUser, useSignOut } from '@/lib/auth/use-current-user'
import { useConfirmSignUp, useResendCode, useSignUp } from '../api/mutations'
import { useOnboardingStore } from '../store'
import { AccountCard } from './account-card'
import { AnswersSummary } from './answers-summary'
import { ConfirmCodeForm } from './confirm-code-form'
import { OnboardingHeader } from './onboarding-header'
import { ProgressTiles } from './progress-tiles'
import { SignedInCard } from './signed-in-card'

const NEXT_STEP = '/onboarding/where-you-watch'

/** Onboarding step 1: create the account, then confirm the emailed code. */
export function SignUpPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const hasAnswers = useOnboardingStore((state) => state.draft.moods.length > 0)
  // Set once the account exists and Cognito has emailed a code.
  const [pendingEmail, setPendingEmail] = useState<string | null>(null)
  const [socialError, setSocialError] = useState<string>()

  const signUp = useSignUp()
  const confirm = useConfirmSignUp()
  const resend = useResendCode()
  const { data: user } = useCurrentUser()
  const signOut = useSignOut()

  // Nothing to keep yet, so send people back to answer the questions first.
  if (!hasAnswers) return <Navigate to="/" replace />

  const errorText = (error: Error | null) =>
    error ? t(authErrorKey(error)) : undefined

  return (
    <>
      <OnboardingHeader currentStep={1} />
      <main className="mx-auto grid max-w-6xl gap-12 px-6 py-10 lg:grid-cols-[1fr_28rem] lg:items-start lg:gap-16 lg:py-12">
        <div className="flex flex-col gap-6">
          <Link
            to="/"
            className="inline-flex min-h-touch items-center gap-1 self-start text-sm"
          >
            <ChevronLeft aria-hidden="true" className="size-4" />
            {t('signUp.back')}
          </Link>
          <h1 className="text-5xl leading-[1.05] font-extrabold tracking-tight text-white sm:text-6xl">
            {user ? t('signUp.signedInTitle') : t('signUp.title')}
          </h1>
          <p className="max-w-md text-lg text-haze">
            {user ? t('signUp.signedInIntro') : t('signUp.intro')}
          </p>
          <AnswersSummary />
          <ProgressTiles />
        </div>

        {user && !pendingEmail ? (
          <SignedInCard
            email={user.email}
            onContinue={() => void navigate({ to: NEXT_STEP })}
            onSwitchAccount={() => signOut.mutate()}
            isSwitching={signOut.isPending}
          />
        ) : pendingEmail ? (
          <Card>
            <CardContent>
              <ConfirmCodeForm
                email={pendingEmail}
                isPending={confirm.isPending}
                isResending={resend.isPending}
                resent={resend.isSuccess}
                error={errorText(confirm.error ?? resend.error)}
                onSubmit={({ code }) =>
                  confirm.mutate(
                    { email: pendingEmail, code },
                    {
                      onSuccess: ({ signedIn }) =>
                        void navigate({
                          to: signedIn ? NEXT_STEP : '/sign-in',
                        }),
                    },
                  )
                }
                onResend={() => resend.mutate({ email: pendingEmail })}
                onChangeEmail={() => {
                  confirm.reset()
                  resend.reset()
                  setPendingEmail(null)
                }}
              />
            </CardContent>
          </Card>
        ) : (
          <AccountCard
            isPending={signUp.isPending}
            error={errorText(signUp.error) ?? socialError}
            onSubmit={(values) =>
              signUp.mutate(values, {
                onSuccess: ({ needsConfirmation }) => {
                  if (needsConfirmation) setPendingEmail(values.email)
                  else void navigate({ to: NEXT_STEP })
                },
              })
            }
            onSocial={(provider) => {
              setSocialError(undefined)
              // Leaves the site for the provider, so only a failure comes back here.
              signInWithSocial(provider).catch((error: unknown) => {
                // Already signed in (for example from an earlier visit): carry on.
                if (
                  error instanceof Error &&
                  error.name === 'UserAlreadyAuthenticatedException'
                ) {
                  void navigate({ to: NEXT_STEP })
                  return
                }
                setSocialError(t(authErrorKey(error)))
              })
            }}
          />
        )}
      </main>
    </>
  )
}
