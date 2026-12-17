import { SlidersHorizontal } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Badge } from '@/components/badge'
import { Link } from '@/components/link'
import { formatMoods } from '../format-moods'

type PicksHeaderProps = {
  /** The mood labels the person chose, already translated. */
  moodLabels: readonly string[]
  /** How many countries the shown titles come from. */
  countryCount: number
  /** The answers behind the picks, already translated. */
  chips: readonly string[]
}

/** The title of the results, a line about where they come from, the answers behind them, and a way to change them. */
export function PicksHeader({
  moodLabels,
  countryCount,
  chips,
}: PicksHeaderProps) {
  const { t, i18n } = useTranslation()
  const moods = formatMoods(moodLabels, i18n.language)
  const sentence =
    moods.charAt(0).toLocaleUpperCase(i18n.language) + moods.slice(1)

  return (
    <div className="flex flex-col gap-6 lg:flex-row lg:items-start lg:justify-between lg:gap-10">
      <div className="flex flex-col gap-3">
        <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
          {t('picks.results.title')}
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
