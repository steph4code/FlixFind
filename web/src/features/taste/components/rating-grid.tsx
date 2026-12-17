import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { LoadError } from '@/components/load-error'
import { useTasteSuggestions } from '../hooks/use-taste-suggestions'
import { TitleRatingCard } from './title-rating-card'

/** "Seen any of these?": a grid of well-known titles, each with controls for what the person thought of it. */
export function RatingGrid() {
  const { t } = useTranslation()
  const suggestions = useTasteSuggestions()
  const headingId = useId()

  return (
    <section aria-labelledby={headingId} className="flex flex-col gap-6">
      <div className="flex flex-col gap-1">
        <h2 id={headingId} className="text-2xl font-bold text-white">
          {t('taste.grid.title')}
        </h2>
        <p className="text-haze">{t('taste.grid.intro')}</p>
      </div>
      {suggestions.data ? (
        <ul className="grid grid-cols-1 gap-x-4 gap-y-10 sm:grid-cols-2 lg:grid-cols-4">
          {suggestions.data.map((title) => (
            <TitleRatingCard key={title.titleId} title={title} />
          ))}
        </ul>
      ) : suggestions.isError ? (
        <LoadError
          message={t('taste.grid.loadError')}
          onRetry={() => void suggestions.refetch()}
        />
      ) : (
        <p className="text-haze" role="status">
          {t('taste.grid.loading')}
        </p>
      )}
    </section>
  )
}
