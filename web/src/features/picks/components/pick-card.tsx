import { useTranslation } from 'react-i18next'
import { PosterCard } from '@/components/poster-card'
import type { TitleCardDto } from '@/lib/api/generated/types.gen'
import { posterUrl } from '@/lib/tmdb'
import { useDayPeriod } from '@/lib/use-time-of-day'
import { cn } from '@/lib/utils'
import type { OwnedService } from '../../onboarding'
import { firstOwnedService, pickMeta } from '@/lib/title-meta'
import { PickActions } from './pick-actions'

type PickCardProps = {
  title: TitleCardDto
  /** 1 for the best match. */
  rank: number
  /** The big card at the top for the number one pick. */
  featured?: boolean
  /** The services the person has. */
  myServices: readonly OwnedService[]
  className?: string
}

/**
 * One pick: poster, rank, name, a line of facts, the tagline, why it was picked, where to watch it, and the reaction buttons.
 * A list item. The featured card lays the poster beside the text; the others put it beside the name and facts only.
 */
export function PickCard({
  title,
  rank,
  featured = false,
  myServices,
  className,
}: PickCardProps) {
  const { t, i18n } = useTranslation()
  const period = useDayPeriod()
  const service = firstOwnedService(title, myServices)

  const poster = (
    // The name is in the heading, so the poster is only decoration for a screen reader.
    <div aria-hidden="true" className={featured ? 'w-40 sm:w-56' : 'w-24'}>
      <PosterCard
        title={title.title}
        imageUrl={posterUrl(title.posterPath, featured ? 'w500' : 'w342')}
        className="w-full"
      />
    </div>
  )

  const headline = (
    <div className="flex min-w-0 flex-col gap-1.5">
      {featured ? (
        <p className="text-sm font-medium text-marigold">
          {t(`picks.card.top.${period}`)}
        </p>
      ) : null}
      <h2
        className={cn(
          'flex items-baseline gap-3 font-extrabold text-white',
          featured ? 'text-3xl sm:text-4xl' : 'text-xl',
        )}
      >
        <span aria-hidden="true" className="text-marigold">
          {rank}
        </span>
        <span className="min-w-0">{title.title}</span>
      </h2>
      <p className="text-sm text-haze">{pickMeta(title, t, i18n.language)}</p>
    </div>
  )

  const body = (
    <div className="flex flex-col items-start gap-3">
      {title.tagline ? (
        <p className={cn('line-clamp-2 text-white', featured && 'text-lg')}>
          {title.tagline}
        </p>
      ) : null}
      {title.why ? (
        <p className="text-sm text-haze italic">
          <span className="sr-only">{t('picks.card.why')} </span>
          {title.why}
        </p>
      ) : null}
      {service ? (
        <p className="inline-flex min-h-touch items-center rounded-full bg-white px-5 font-semibold text-ink">
          {t('picks.card.onService', { service: service.name })}
        </p>
      ) : null}
      <PickActions titleId={title.titleId} titleName={title.title} />
    </div>
  )

  if (featured) {
    return (
      <li
        className={cn(
          'flex flex-col gap-5 rounded-card border border-marigold bg-ink-raised p-5 sm:flex-row sm:gap-8 sm:p-8',
          className,
        )}
      >
        <div className="shrink-0">{poster}</div>
        <div className="flex min-w-0 flex-col gap-4">
          {headline}
          {body}
        </div>
      </li>
    )
  }

  return (
    <li
      className={cn(
        'grid grid-cols-[6rem_1fr] gap-x-4 gap-y-4 rounded-card border border-line bg-ink-raised p-4',
        className,
      )}
    >
      {poster}
      {headline}
      <div className="col-span-2">{body}</div>
    </li>
  )
}
