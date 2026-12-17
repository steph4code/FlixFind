import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { Checkbox } from '@/components/checkbox'
import { Select, type SelectOption } from '@/components/select'
import { ToggleGroup, type ToggleGroupOption } from '@/components/toggle-group'
import { countryName } from '@/lib/country-name'
import {
  ALL,
  type WatchlistFilters as Filters,
  type WatchlistKindFilter,
  type WatchlistSort,
} from '../watchlist-filters'

type WatchlistFiltersProps = Filters & {
  sort: WatchlistSort
  /** Origin country codes among the saved titles. */
  countries: readonly string[]
  onFiltersChange: (patch: Partial<Filters>) => void
  onSortChange: (sort: WatchlistSort) => void
}

/** The bar above the list: kind, only on my services, country, and sort. */
export function WatchlistFilters({
  kind,
  onlyMine,
  country,
  sort,
  countries,
  onFiltersChange,
  onSortChange,
}: WatchlistFiltersProps) {
  const { t, i18n } = useTranslation()
  const countryLabelId = useId()
  const sortLabelId = useId()

  const kinds: ToggleGroupOption<WatchlistKindFilter>[] = [
    { value: ALL, label: t('watchlist.filters.kind.all') },
    { value: 'tv', label: t('watchlist.filters.kind.tv') },
    { value: 'movie', label: t('watchlist.filters.kind.movie') },
  ]
  const countryOptions: SelectOption<string>[] = [
    { value: ALL, label: t('watchlist.filters.country.all') },
    ...countries
      .map((code) => ({ value: code, label: countryName(code, i18n.language) }))
      .sort((a, b) => a.label.localeCompare(b.label, i18n.language)),
  ]
  const sortOptions: SelectOption<WatchlistSort>[] = [
    { value: 'recent', label: t('watchlist.filters.sort.recent') },
    { value: 'title', label: t('watchlist.filters.sort.title') },
    { value: 'rating', label: t('watchlist.filters.sort.rating') },
  ]

  return (
    <div
      role="group"
      aria-label={t('watchlist.filters.label')}
      className="flex flex-wrap items-center gap-x-4 gap-y-2"
    >
      <ToggleGroup
        type="single"
        variant="pill"
        aria-label={t('watchlist.filters.kind.label')}
        options={kinds}
        value={kind}
        onValueChange={(next) => onFiltersChange({ kind: next })}
      />
      <Checkbox
        variant="inline"
        label={t('watchlist.filters.onlyMine')}
        checked={onlyMine}
        onCheckedChange={(next) => onFiltersChange({ onlyMine: next })}
      />
      <span id={countryLabelId} className="sr-only">
        {t('watchlist.filters.country.label')}
      </span>
      <Select
        variant="pill"
        aria-labelledby={countryLabelId}
        options={countryOptions}
        value={country}
        onValueChange={(next) => onFiltersChange({ country: next })}
      />
      <span id={sortLabelId} className="sr-only">
        {t('watchlist.filters.sort.label')}
      </span>
      <Select
        variant="pill"
        aria-labelledby={sortLabelId}
        options={sortOptions}
        value={sort}
        onValueChange={onSortChange}
        className="sm:ml-auto"
      />
    </div>
  )
}
