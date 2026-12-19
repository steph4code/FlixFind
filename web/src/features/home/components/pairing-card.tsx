import { useTranslation } from 'react-i18next'
import { BookmarkToggle } from '@/components/bookmark-toggle'
import { PosterCard } from '@/components/poster-card'
import type { PairingDto } from '@/lib/api/generated/types.gen'
import { countryName } from '@/lib/country-name'
import { posterUrl } from '@/lib/tmdb'

type PairingCardProps = {
  pairing: PairingDto
  /** Already translated, for example "Netflix". Shown in the footer, beside the save button when there is one. */
  streaming?: string
  saved?: boolean
  /** Leave out to show no save button. */
  onToggleSaved?: (saved: boolean) => void
}

/**
 * One "if you like" pair: the title they may know, the one to try, why they match, and a footer with where it
 * streams and a way to save it.
 */
export function PairingCard({
  pairing,
  streaming,
  saved = false,
  onToggleSaved,
}: PairingCardProps) {
  const { t, i18n } = useTranslation()
  const { liked, recommended } = pairing

  return (
    <article
      aria-label={t('home.pairings.card', {
        liked: liked.name,
        recommended: recommended.title,
      })}
      className="flex h-full w-full flex-col gap-6 rounded-card border border-line bg-ink-raised p-6"
    >
      <div className="flex items-center gap-3">
        <div aria-hidden="true" className="w-10 shrink-0">
          <PosterCard
            title={liked.name}
            imageUrl={posterUrl(liked.posterPath, 'w185')}
            className="w-full rounded-field p-0"
          />
        </div>
        <div className="min-w-0">
          <p className="text-sm text-haze">{t('home.pairings.youLiked')}</p>
          <p className="truncate font-semibold text-white">{liked.name}</p>
        </div>
      </div>

      <div className="flex gap-4">
        <div aria-hidden="true" className="w-28 shrink-0">
          <PosterCard
            title={recommended.title}
            imageUrl={posterUrl(recommended.posterPath, 'w342')}
            className="w-full"
          />
        </div>
        <div className="flex min-w-0 flex-col gap-1.5">
          <p className="text-sm font-medium text-marigold">
            {t('home.pairings.tryThis')}
          </p>
          <h3 className="text-2xl leading-tight font-extrabold text-white">
            {recommended.title}
          </h3>
          <p className="text-sm text-haze">
            {countryName(recommended.originCountry, i18n.language)}
          </p>
          <p className="mt-1 text-haze">{pairing.reason}</p>
        </div>
      </div>

      {streaming || onToggleSaved ? (
        <div className="mt-auto flex items-center justify-between gap-3 border-t border-line pt-4">
          <p className="text-sm font-medium text-white">{streaming}</p>
          {onToggleSaved ? (
            <BookmarkToggle
              pressed={saved}
              onPressedChange={onToggleSaved}
              label={t('home.pairings.save', { title: recommended.title })}
            />
          ) : null}
        </div>
      ) : null}
    </article>
  )
}
