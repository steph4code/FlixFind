import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import {
  useFilterOptions,
  type FilterChoices,
} from '../hooks/use-filter-options'
import { useFiltersDefaults } from '../hooks/use-filters-defaults'
import { FiltersForm } from './filters-form'
import { LoadError } from '@/components/load-error'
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
          <FiltersFormLoader choices={options.data} />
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

/** Waits for the person's saved defaults too, so the form never starts empty and then jumps. */
function FiltersFormLoader({ choices }: { choices: FilterChoices }) {
  const { t } = useTranslation()
  const offered = useMemo(
    () => ({
      ratings: choices.ratings.map((option) => option.value),
      votes: choices.votes.map((option) => option.value),
    }),
    [choices],
  )
  const defaults = useFiltersDefaults(offered)

  if (defaults.data) {
    return <FiltersForm choices={choices} defaults={defaults.data} />
  }
  if (defaults.isError) {
    return (
      <LoadError
        message={t('onboarding.filters.loadError')}
        onRetry={defaults.retry}
      />
    )
  }
  return (
    <p className="text-haze" role="status">
      {t('onboarding.filters.loading')}
    </p>
  )
}
