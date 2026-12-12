import { Navigate, useNavigate } from '@tanstack/react-router'
import { ChevronLeft } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from '@/components/link'
import { useOnboardingStore } from '../store'
import { AccountCard } from './account-card'
import { AnswersSummary } from './answers-summary'
import { OnboardingHeader } from './onboarding-header'
import { ProgressTiles } from './progress-tiles'

/**
 * STUB: stands in for account creation until Cognito is connected (phase 4).
 * It accepts any valid form and sends people to the next step. The draft is kept.
 */
async function createAccountStub(): Promise<void> {}

/** Onboarding step 1: create the account. */
export function SignUpPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const hasAnswers = useOnboardingStore((state) => state.draft.moods.length > 0)

  // Nothing to keep yet, so send people back to answer the questions first.
  if (!hasAnswers) return <Navigate to="/" replace />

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
            {t('signUp.title')}
          </h1>
          <p className="max-w-md text-lg text-haze">{t('signUp.intro')}</p>
          <AnswersSummary />
          <ProgressTiles />
        </div>
        <AccountCard
          onSubmit={async () => {
            await createAccountStub()
            await navigate({ to: '/onboarding/where-you-watch' })
          }}
          // STUB: social sign-in arrives with Cognito (phase 4).
          onSocial={() => {}}
        />
      </main>
    </>
  )
}
