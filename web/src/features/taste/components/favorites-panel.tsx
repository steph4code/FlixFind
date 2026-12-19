import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Card, CardContent } from '@/components/card'
import { Combobox, type ComboboxOption } from '@/components/combobox'
import { Label } from '@/components/label'
import { LoadError } from '@/components/load-error'
import { RemovableChip } from '@/components/removable-chip'
import { useFavorites } from '@/features/reactions'
import { MIN_LOOKUP_LENGTH, useTitleLookup } from '../hooks/use-title-lookup'
import { titleMeta } from '../title-meta'
import { TitlePoster } from './title-poster'

/** "Add your favorites": up to three titles the person loved, found by name. The strongest clue search gets. */
export function FavoritesPanel() {
  const { t, i18n } = useTranslation()
  const headingId = useId()
  const inputId = useId()
  const [query, setQuery] = useState('')
  const { favorites, isLoadError, isSaveError, isFull, add, remove, retry } =
    useFavorites()
  const lookup = useTitleLookup(query)

  const taken = new Set(favorites.map((title) => String(title.titleId)))
  const matches = lookup.titles.filter(
    (title) => !taken.has(String(title.titleId)),
  )
  const options: ComboboxOption[] = matches.map((title) => ({
    value: String(title.titleId),
    label: title.name,
    description: titleMeta(title, t, i18n.language),
    leading: <TitlePoster posterPath={title.posterPath} />,
  }))
  const typed = query.trim()
  const status =
    typed.length < MIN_LOOKUP_LENGTH
      ? ''
      : lookup.isLoading
        ? t('taste.favorites.searching')
        : t('taste.favorites.results', { count: options.length, query: typed })

  const label = t(
    favorites.length === 0
      ? 'taste.favorites.searchLabelFirst'
      : 'taste.favorites.searchLabel',
  )

  return (
    <Card className="py-7">
      <CardContent className="flex flex-col gap-4">
        <section aria-labelledby={headingId} className="flex flex-col gap-4">
          <div className="flex flex-col gap-1">
            <h2 id={headingId} className="text-2xl font-bold text-white">
              {t('taste.favorites.title')}
            </h2>
            <p className="text-sm text-haze">{t('taste.favorites.intro')}</p>
          </div>

          {favorites.length > 0 ? (
            <ul
              aria-label={t('taste.favorites.listLabel')}
              className="flex flex-wrap gap-3"
            >
              {favorites.map((title) => (
                <li key={title.titleId}>
                  <RemovableChip
                    leading={<TitlePoster posterPath={title.posterPath} />}
                    removeLabel={t('taste.favorites.remove', {
                      title: title.name,
                    })}
                    onRemove={() => remove(title.titleId)}
                  >
                    {title.name}
                  </RemovableChip>
                </li>
              ))}
            </ul>
          ) : null}

          {isFull ? (
            <p className="text-haze">{t('taste.favorites.full')}</p>
          ) : (
            <div className="flex flex-col gap-2">
              <Label
                htmlFor={inputId}
                className="text-base font-semibold text-white"
              >
                {label}
              </Label>
              <Combobox
                inputId={inputId}
                aria-label={label}
                placeholder={t('taste.favorites.placeholder')}
                query={query}
                onQueryChange={setQuery}
                options={options}
                onSelect={(value) => {
                  add(value)
                  setQuery('')
                }}
                actionLabel={t('taste.favorites.add')}
                emptyText={t('taste.favorites.empty', { query: typed })}
                status={status}
                minQueryLength={MIN_LOOKUP_LENGTH}
                loading={lookup.isLoading}
              />
            </div>
          )}

          {lookup.isError ? (
            <p role="alert" className="text-sm text-error-text">
              {t('taste.favorites.lookupError')}
            </p>
          ) : null}
          {isSaveError ? (
            <p role="alert" className="text-sm text-error-text">
              {t('reactions.saveError')}
            </p>
          ) : null}
          {isLoadError ? (
            <LoadError
              message={t('taste.favorites.loadError')}
              onRetry={retry}
            />
          ) : null}
        </section>
      </CardContent>
    </Card>
  )
}
