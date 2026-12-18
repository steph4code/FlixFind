import { useTranslation } from 'react-i18next'
import { BookmarkToggle } from '@/components/bookmark-toggle'
import { PosterCard } from '@/components/poster-card'
import type { PairingDto } from '@/lib/api/generated/types.gen'
import { countryName } from '@/lib/country-name'
import { firstOwnedService } from '@/lib/title-meta'
import { posterUrl } from '@/lib/tmdb'
import type { OwnedService } from '../../onboarding'

type PairingCardProps = {
  pairing: PairingDto
  /** The services the person has. */
  myServices: readonly OwnedService[]
  saved: boolean
  onToggleSaved: (saved: boolean) => void
}

/** One "if you like" pair: the title they may know, the one to try, why they match, and where it streams for them. */
export function PairingCard({
  pairing,
  myServices,
  saved,
  onToggleSaved,
}: PairingCardProps) {
  const { t, i18n } = useTranslation()
  const { liked, recommended } = pairing
  const service = firstOwnedService(recommended, myServices)

  return (
    <article
      aria-label={t('home.pairings.card', {
        liked: liked.name,
        recommended: recommended.title,
      })}
      className="flex h-full w-full flex-col gap-5 rounded-card border border-line bg-ink-raised p-6"
    >
      <div className="flex items-center gap-4">
        <div aria-hidden="true" className="w-14 shrink-0">
          <PosterCard
            title={liked.name}
            imageUrl={posterUrl(liked.posterPath, 'w185')}
            className="w-full rounded-field p-0"
          />
        </div>
        <div className="min-w-0">
          <p className="text-sm font-medium text-haze">
            {t('home.pairings.youLiked')}
          </p>
          <p className="truncate font-semibold text-white">{liked.name}</p>
          <p className="text-sm text-haze">
            {countryName(liked.originCountry, i18n.language)}
          </p>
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
        <div className="flex min-w-0 flex-col gap-2">
          <p className="text-sm font-medium text-marigold">
            {t('home.pairings.tryThis')}
          </p>
          <h3 className="text-xl leading-tight font-extrabold text-white">
            {recommended.title}
          </h3>
          <p className="text-sm text-haze">
            {countryName(recommended.originCountry, i18n.language)}
          </p>
          <p className="text-white">{pairing.reason}</p>
        </div>
      </div>

      <div className="mt-auto flex items-center justify-between gap-3 border-t border-line pt-4">
        <p className="text-sm font-medium text-white">
          {service
            ? t('home.pairings.onService', { service: service.name })
            : t('home.pairings.notOnYourServices')}
        </p>
        <BookmarkToggle
          pressed={saved}
          onPressedChange={onToggleSaved}
          label={t('home.pairings.save', { title: recommended.title })}
        />
      </div>
    </article>
  )
}
