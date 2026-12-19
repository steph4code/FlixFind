import { SlidersHorizontal } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Badge } from '@/components/badge'
import { Link } from '@/components/link'
import { useDayPeriod } from '@/lib/use-time-of-day'
import { formatMoods } from '../format-moods'

type PicksHeaderProps = {
  /** The mood labels the person chose, already translated. */
  moodLabels: readonly string[]
  /** How many countries the shown titles come from. */
  countryCount: number
  /** The answers behind the picks, already translated. */
  chips: readonly string[]
  /** The names of the streaming services the person has, already translated. */
  services?: readonly string[]
  /** What the person typed in the notes box. Empty when nothing. */
  notes?: string
}

/** The title of the results, a line about where they come from, the answers behind them, and a way to change them. */
export function PicksHeader({
  moodLabels,
  countryCount,
  chips,
  services = [],
  notes = '',
}: PicksHeaderProps) {
  const { t, i18n } = useTranslation()
  const period = useDayPeriod()
  const moods = formatMoods(moodLabels, i18n.language)
  const sentence =
    moods.charAt(0).toLocaleUpperCase(i18n.language) + moods.slice(1)

  return (
    <div className="flex flex-col gap-6 lg:flex-row lg:items-start lg:justify-between lg:gap-10">
      <div className="flex flex-col gap-3">
        <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
          {t(`picks.results.title.${period}`)}
        </h1>
        <p className="text-lg text-haze">
          {moods
            ? t('picks.results.subtitle', {
                moods: sentence,
                count: countryCount,
              })
            : t('picks.results.subtitleGeneric', { count: countryCount })}
        </p>
      </div>
      <div className="flex flex-col gap-2 lg:max-w-xl lg:items-start">
        <ul
          aria-label={t('picks.results.filtersLabel')}
          className="flex flex-wrap gap-2"
        >
          {chips.map((chip, index) => (
            <li key={`${index}-${chip}`}>
              <Badge>{chip}</Badge>
            </li>
          ))}
        </ul>
        {services.length > 0 ? (
          <div className="flex flex-col gap-2">
            <p className="text-sm text-haze">
              {t('picks.results.servicesLabel')}
            </p>
            <ul
              aria-label={t('picks.results.servicesLabel')}
              className="flex flex-wrap gap-2"
            >
              {services.map((service) => (
                <li key={service}>
                  <Badge>{service}</Badge>
                </li>
              ))}
            </ul>
          </div>
        ) : null}
        {notes ? (
          <p className="text-sm text-haze">
            <span className="font-medium text-white">
              {t('picks.results.noteLabel')}
            </span>{' '}
            {notes}
          </p>
        ) : null}
        <Link
          to="/onboarding/filters"
          className="inline-flex min-h-touch items-center gap-1.5 font-medium underline"
        >
          <SlidersHorizontal aria-hidden="true" className="size-4" />
          {t('picks.results.editFilters')}
        </Link>
      </div>
    </div>
  )
}
