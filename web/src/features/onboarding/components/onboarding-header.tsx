import { UserRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { AccountMenu } from '@/components/account-menu'
import { Button } from '@/components/button'
import { Link } from '@/components/link'
import { Logo } from '@/components/logo'
import { Tooltip } from '@/components/tooltip'
import { useCurrentUser, useSignOut } from '@/lib/auth/use-current-user'
import { StepProgress, type OnboardingStep } from './step-progress'

type OnboardingHeaderProps = {
  /** 1-based number of the current onboarding step. */
  currentStep: number
}

export function OnboardingHeader({ currentStep }: OnboardingHeaderProps) {
  const { t } = useTranslation()
  const { data: user } = useCurrentUser()
  const signOut = useSignOut()
  const signedInAs = t('onboarding.header.signedInAs', {
    email: user?.email ?? t('onboarding.header.yourAccount'),
  })
  const steps: OnboardingStep[] = [
    { id: 'account', label: t('onboarding.steps.account') },
    { id: 'where', label: t('onboarding.steps.where') },
    { id: 'filters', label: t('onboarding.steps.filters') },
    { id: 'taste', label: t('onboarding.steps.taste') },
  ]

  return (
    <header className="border-b border-line bg-ink-header">
      <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-x-6 gap-y-1 px-6 py-2">
        <Logo />
        <StepProgress steps={steps} currentStep={currentStep} />
        {user?.signInMethod === 'google' ? (
          <AccountMenu />
        ) : user ? (
          <div className="flex items-center text-sm text-haze">
            <Tooltip content={signedInAs}>
              <Button
                variant="ghost"
                size="header"
                className="w-touch px-0"
                aria-label={signedInAs}
              >
                <UserRound aria-hidden="true" className="size-5" />
              </Button>
            </Tooltip>
            <Button
              variant="ghost"
              size="header"
              className="pl-0"
              disabled={signOut.isPending}
              onClick={() => signOut.mutate()}
            >
              {t('onboarding.header.signOut')}
            </Button>
          </div>
        ) : (
          <p className="text-sm text-haze">
            <span className="hidden lg:inline">
              {t('onboarding.header.haveAccount')}{' '}
            </span>
            <Link
              to="/sign-in"
              className="inline-flex min-h-touch items-center font-medium underline"
            >
              {t('onboarding.header.signIn')}
            </Link>
          </p>
        )}
      </div>
    </header>
  )
}
