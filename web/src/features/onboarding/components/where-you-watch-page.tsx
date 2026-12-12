import { useTranslation } from 'react-i18next'
import { OnboardingHeader } from './onboarding-header'

/** Onboarding step 2. Stub: the real page is built in a later phase. */
export function WhereYouWatchPage() {
  const { t } = useTranslation()
  return (
    <>
      <OnboardingHeader currentStep={2} />
      <main className="mx-auto max-w-6xl px-6 py-10">
        <h1 className="text-4xl font-extrabold text-white">
          {t('whereYouWatch.title')}
        </h1>
        <p className="mt-4 text-haze">{t('whereYouWatch.stub')}</p>
      </main>
    </>
  )
}
