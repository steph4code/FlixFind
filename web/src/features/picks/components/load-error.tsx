import { useTranslation } from 'react-i18next'
import { LoadError } from '@/components/load-error'

type PicksLoadErrorProps = {
  onRetry: () => void
}

/** The full-page message when the search failed, with a button to try again. */
export function PicksLoadError({ onRetry }: PicksLoadErrorProps) {
  const { t } = useTranslation()
  return (
    <main className="flex min-h-screen flex-col items-center justify-center gap-6 bg-ink px-6 py-12 text-center">
      <h1 className="text-3xl font-extrabold text-white sm:text-5xl">
        {t('picks.loadError.title')}
      </h1>
      <LoadError message={t('picks.loadError.message')} onRetry={onRetry} />
    </main>
  )
}
