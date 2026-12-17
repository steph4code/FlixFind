import type { TFunction } from 'i18next'
import { countryName } from '@/lib/country-name'

type SourceContext = {
  t: TFunction
  language: string
  /** The name of a saved title by id, to say which title a "liked" save came from. */
  titleName: (titleId: string) => string | undefined
}

/**
 * Where a save came from, in words: "your picks", "because you liked Dark", "mood: Cozy" ...
 * The API stores a short code (`picks`, `liked:<titleId>`, `mood:<slug>`, `country:<code>`).
 * Returns null for no source or one we don't know, so the row just leaves it out.
 */
export function describeSource(
  source: string | null | undefined,
  { t, language, titleName }: SourceContext,
): string | null {
  if (!source) return null
  const [kind, ...rest] = source.split(':')
  const value = rest.join(':')

  switch (kind) {
    case 'picks':
      return t('watchlist.source.picks')
    case 'liked': {
      if (!value) return null
      const name = titleName(value)
      return name
        ? t('watchlist.source.liked', { title: name })
        : t('watchlist.source.likedFallback')
    }
    case 'mood':
      return value
        ? t('watchlist.source.mood', {
            mood: t(`tags.${value}`, { defaultValue: value }),
          })
        : null
    case 'country':
      return value
        ? t('watchlist.source.country', {
            country: countryName(value.toUpperCase(), language),
          })
        : null
    default:
      return null
  }
}
