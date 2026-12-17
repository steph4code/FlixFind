import { Meh, ThumbsDown, ThumbsUp } from 'lucide-react'
import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { RatingButtons, type RatingOption } from '@/components/rating-buttons'
import { RATINGS, useTitleReaction } from '../../reactions'

const ICONS = { liked: ThumbsUp, okay: Meh, disliked: ThumbsDown } as const

/** How long the chosen answer stays on screen before the row goes. */
export const RATED_PAUSE_MS = 1200

type WatchedPromptProps = {
  titleId: number | string
  /** The title's name, so a screen reader can say what the choices are about. */
  titleName: string
  /** Called after they answer, or skip. */
  onDone: () => void
}

/** "How was it?" for a title the person just watched. Saves the rating as a reaction. */
export function WatchedPrompt({
  titleId,
  titleName,
  onDone,
}: WatchedPromptProps) {
  const { t } = useTranslation()
  const { state, isSaveError, setRating } = useTitleReaction(titleId)
  const pause = useRef<ReturnType<typeof setTimeout>>(undefined)

  useEffect(() => () => clearTimeout(pause.current), [])

  const options: RatingOption<(typeof RATINGS)[number]>[] = RATINGS.map(
    (value) => ({
      value,
      label: t(`reactions.${value}`),
      icon: ICONS[value],
    }),
  )

  return (
    <div className="flex w-full max-w-sm flex-col items-stretch gap-2">
      <p className="font-semibold text-white">{t('watchlist.row.howWas')}</p>
      <RatingButtons
        aria-label={t('reactions.groupLabel', { title: titleName })}
        options={options}
        value={state?.rating ?? null}
        onValueChange={(rating) => {
          setRating(rating)
          clearTimeout(pause.current)
          if (rating) pause.current = setTimeout(onDone, RATED_PAUSE_MS)
        }}
        caption={
          state?.rating ? t(`reactions.${state.rating}`) : t('reactions.prompt')
        }
        disabled={!state}
      />
      {isSaveError ? (
        <p role="alert" className="text-sm text-error-text">
          {t('reactions.saveError')}
        </p>
      ) : null}
      <Button variant="ghost" className="self-start" onClick={onDone}>
        {t('watchlist.row.skip')}
      </Button>
    </div>
  )
}
