import { useTranslation } from 'react-i18next'
import { useFilterOptions } from '../hooks/use-filter-options'
import { FiltersForm } from './filters-form'
import { LoadError } from './load-error'
import { OnboardingHeader } from './onboarding-header'

/** Onboarding step 3: the filters that narrow every pick. All of them are optional. */
export function FiltersPage() {
  const { t } = useTranslation()
  const options = useFilterOptions()

  return (
    <>
      <OnboardingHeader currentStep={3} />
      <main className="mx-auto max-w-6xl px-6 py-10">
        {options.data ? (
          <FiltersForm choices={options.data} />
        ) : options.isError ? (
          <LoadError
            message={t('onboarding.filters.loadError')}
            onRetry={() => void options.refetch()}
          />
        ) : (
          <p className="text-haze" role="status">
            {t('onboarding.filters.loading')}
          </p>
        )}
      </main>
    </>
  )
}
