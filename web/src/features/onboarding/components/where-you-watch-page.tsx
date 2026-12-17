import { useTranslation } from 'react-i18next'
import { useWhereDefaults } from '../hooks/use-where-defaults'
import { LoadError } from '@/components/load-error'
import { OnboardingHeader } from './onboarding-header'
import { WhereForm } from './where-form'

/** Onboarding step 2: the person's country and the streaming services they have. */
export function WhereYouWatchPage() {
  const { t } = useTranslation()
  const defaults = useWhereDefaults()

  return (
    <>
      <OnboardingHeader currentStep={2} />
      <main className="mx-auto max-w-6xl px-6 py-10">
        {defaults.data ? (
          <WhereForm defaults={defaults.data} />
        ) : defaults.isError ? (
          <LoadError
            message={t('onboarding.where.loadError')}
            onRetry={() => void defaults.retry()}
          />
        ) : (
          <p className="text-haze" role="status">
            {t('onboarding.where.loading')}
          </p>
        )}
      </main>
    </>
  )
}
