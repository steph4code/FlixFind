import { useTranslation } from 'react-i18next'
import { SkeletonTiles } from '@/components/skeleton-tiles'

/** The wait while the saved titles load: a status for screen readers and tiles filling up. */
export function WatchlistLoading() {
  const { t } = useTranslation()
  return (
    <main className="mx-auto flex max-w-6xl flex-col gap-8 px-6 py-10">
      <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
        {t('watchlist.title')}
      </h1>
      <div role="status" className="sr-only">
        {t('watchlist.loading.status')}
      </div>
      <SkeletonTiles />
    </main>
  )
}
