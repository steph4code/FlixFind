import { useTranslation } from 'react-i18next'

/** The person's saved titles. Only the page frame so far. */
export function WatchlistPage() {
  const { t } = useTranslation()
  return (
    <main className="mx-auto max-w-6xl px-6 py-12">
      <h1 className="text-4xl font-extrabold tracking-tight text-white">
        {t('watchlist.title')}
      </h1>
      <p className="mt-4 text-lg text-haze">{t('watchlist.intro')}</p>
    </main>
  )
}
