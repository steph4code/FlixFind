import { Trash2 } from 'lucide-react'
import type { FocusEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Badge } from '@/components/badge'
import { Button } from '@/components/button'
import { PosterCard } from '@/components/poster-card'
import type { WatchlistTitleDto } from '@/lib/api/generated/types.gen'
import {
  firstOwnedService,
  pickMeta,
  type OwnedServiceLike,
} from '@/lib/title-meta'
import { posterUrl } from '@/lib/tmdb'
import { cn } from '@/lib/utils'
import { watchlistRowId } from '../row-id'
import { describeSource } from '../source'
import { WatchedPrompt } from './watched-prompt'

type WatchlistRowProps = {
  title: WatchlistTitleDto
  /** The services the person has. */
  myServices: readonly OwnedServiceLike[]
  /** The name of a saved title by id, so "because you liked ..." can say which one. */
  titleName: (titleId: string) => string | undefined
  /** Set once the title has left the list but the row is still here: asking how it was, or offering undo. */
  exit?: 'watched' | 'removed'
  /** Ring the row, for the one "Pick one for me" chose. */
  highlighted?: boolean
  onWatched: () => void
  onRemove: () => void
  onUndo: () => void
  /** The follow-up is over: let the row go. */
  onDismiss: () => void
  /** Focus left the row, so the highlight can end. */
  onHighlightEnd?: () => void
  className?: string
}

/** One saved title: poster, name, a line of facts, the tagline, where it streams for you, when it was saved, and what to do with it. */
export function WatchlistRow({
  title,
  myServices,
  titleName,
  exit,
  highlighted = false,
  onWatched,
  onRemove,
  onUndo,
  onDismiss,
  onHighlightEnd,
  className,
}: WatchlistRowProps) {
  const { t, i18n } = useTranslation()
  const service = firstOwnedService(title, myServices)
  const source = describeSource(title.source, {
    t,
    language: i18n.language,
    titleName,
  })
  const date = new Intl.DateTimeFormat(i18n.language, {
    month: 'short',
    day: 'numeric',
  }).format(new Date(title.addedAt))

  const handleBlur = (event: FocusEvent<HTMLLIElement>) => {
    if (!event.currentTarget.contains(event.relatedTarget)) onHighlightEnd?.()
  }

  return (
    <li
      id={watchlistRowId(title.titleId)}
      tabIndex={-1}
      onBlur={highlighted ? handleBlur : undefined}
      className={cn(
        'grid grid-cols-[6rem_1fr] gap-x-4 rounded-card border border-line bg-ink-raised p-4 outline-none sm:grid-cols-[7rem_1fr] sm:gap-x-6',
        highlighted && 'border-marigold ring-2 ring-marigold',
        className,
      )}
    >
      {/* The name is in the heading, so the poster is only decoration for a screen reader. */}
      <div aria-hidden="true">
        <PosterCard
          title={title.title}
          imageUrl={posterUrl(title.posterPath, 'w342')}
          className="w-full"
        />
      </div>
      <div className="flex min-w-0 flex-col items-start gap-3">
        <div className="flex flex-col gap-1.5">
          <h2 className="text-xl font-extrabold text-white">{title.title}</h2>
          {exit ? null : (
            <p className="text-sm text-haze">
              {pickMeta(title, t, i18n.language)}
            </p>
          )}
        </div>
        {exit === 'removed' ? (
          <div className="flex flex-wrap items-center gap-3">
            <p className="text-haze">{t('watchlist.row.removed')}</p>
            <Button
              variant="secondary"
              aria-label={t('watchlist.row.undoLabel', { title: title.title })}
              onClick={onUndo}
            >
              {t('watchlist.row.undo')}
            </Button>
          </div>
        ) : exit === 'watched' ? (
          <WatchedPrompt
            titleId={title.titleId}
            titleName={title.title}
            onDone={onDismiss}
          />
        ) : (
          <>
            {title.tagline ? (
              <p className="line-clamp-2 text-white">{title.tagline}</p>
            ) : null}
            {service ? (
              <p className="inline-flex min-h-touch items-center rounded-full bg-white px-5 font-semibold text-ink">
                {t('watchlist.row.onService', { service: service.name })}
              </p>
            ) : (
              <Badge>{t('watchlist.row.notOnYourServices')}</Badge>
            )}
            <p className="text-sm text-haze">
              {source
                ? t('watchlist.row.savedFrom', { date, source })
                : t('watchlist.row.saved', { date })}
            </p>
            <div
              role="group"
              aria-label={t('watchlist.row.actions', { title: title.title })}
              className="flex items-center gap-2"
            >
              <Button variant="secondary" onClick={onWatched}>
                {t('watchlist.row.watched')}
              </Button>
              <Button
                variant="ghost"
                className="w-touch px-0"
                aria-label={t('watchlist.row.remove', { title: title.title })}
                onClick={onRemove}
              >
                <Trash2 aria-hidden="true" className="size-5" />
              </Button>
            </div>
          </>
        )}
      </div>
    </li>
  )
}
