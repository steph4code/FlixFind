import { useTranslation } from 'react-i18next'
import { useWhereStore } from '../../onboarding'
import { useMoodLabels } from '../hooks/use-mood-labels'
import { useSearchPages } from '../hooks/use-search-pages'
import { useSearchText } from '../hooks/use-search-text'
import { PicksLoadError } from './load-error'
import { PicksLoading } from './picks-loading'

/** The picks screen. For now: the wait while the search runs, and a retry if it fails. */
export function PicksPage() {
  const { t } = useTranslation()
  const text = useSearchText()
  const moodLabels = useMoodLabels()
  const country = useWhereStore((s) => s.homeCountry)
  const search = useSearchPages(text, country ?? undefined)

  if (search.isLoadError) return <PicksLoadError onRetry={search.retry} />
  if (search.isLoading) return <PicksLoading moodLabels={moodLabels} />

  return (
    <main className="mx-auto max-w-6xl px-6 py-10">
      <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
        {t('picks.results.title')}
      </h1>
    </main>
  )
}
