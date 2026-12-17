import { useTranslation } from 'react-i18next'
import { Link } from '@/components/link'

/** What shows when the search found nothing: a plain message and a way back to the filters. */
export function EmptyResults() {
  const { t } = useTranslation()
  return (
    <section className="flex flex-col items-start gap-3 rounded-card border border-line bg-ink-raised p-8">
      <h2 className="text-2xl font-bold text-white">
        {t('picks.empty.title')}
      </h2>
      <p className="text-haze">{t('picks.empty.body')}</p>
      <Link to="/onboarding/filters" appearance="button" variant="secondary">
        {t('picks.results.editFilters')}
      </Link>
    </section>
  )
}
