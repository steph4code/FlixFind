import { ThumbsDown, ThumbsUp } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { BookmarkToggle } from '@/components/bookmark-toggle'
import { RatingButtons, type RatingOption } from '@/components/rating-buttons'
import { useTitleReaction, type Rating } from '../../reactions'
import { useWatchlist } from '../../watchlist'

type PickActionsProps = {
  titleId: number | string
  /** The title's name, so a screen reader can say what each button is about. */
  titleName: string
}

/** Thumbs up, thumbs down and "watch later" for one pick. Pressing a lit one again takes it back. */
export function PickActions({ titleId, titleName }: PickActionsProps) {
  const { t } = useTranslation()
  const reaction = useTitleReaction(titleId)
  const watchlist = useWatchlist()

  const options: RatingOption<Rating>[] = [
    {
      value: 'liked',
      label: t('picks.card.like', { title: titleName }),
      icon: ThumbsUp,
      tooltip: t('picks.card.likeTooltip'),
    },
    {
      value: 'disliked',
      label: t('picks.card.dislike', { title: titleName }),
      icon: ThumbsDown,
      tooltip: t('picks.card.dislikeTooltip'),
    },
  ]

  return (
    <div
      role="group"
      aria-label={t('picks.card.actions', { title: titleName })}
      className="flex items-center gap-2"
    >
      <RatingButtons
        size="icon"
        aria-label={t('reactions.groupLabel', { title: titleName })}
        options={options}
        value={reaction.state?.rating ?? null}
        onValueChange={(rating) => reaction.setRating(rating)}
        disabled={!reaction.state}
      />
      <BookmarkToggle
        label={t('picks.card.save', { title: titleName })}
        tooltip={t('picks.card.saveTooltip')}
        pressed={watchlist.has(titleId)}
        onPressedChange={() => watchlist.toggle(titleId, 'picks')}
        disabled={!watchlist.ids}
      />
    </div>
  )
}
