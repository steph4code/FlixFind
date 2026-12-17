import { Meh, ThumbsDown, ThumbsUp } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Checkbox } from '@/components/checkbox'
import { RatingButtons, type RatingOption } from '@/components/rating-buttons'
import { Toggle } from '@/components/toggle'
import { useTitleReaction } from '../hooks/use-title-reaction'
import { isEmpty, RATINGS, type Rating } from '../reactions'

const ICONS = { liked: ThumbsUp, okay: Meh, disliked: ThumbsDown } as const

type ReactionPickerProps = {
  titleId: number | string
  /** The title's name, so a screen reader can say what the choices are about. */
  titleName: string
  /** True when the person said they haven't seen it. Kept by the caller, so it can dim the card. */
  notSeen: boolean
  onNotSeenChange: (notSeen: boolean) => void
}

/**
 * Lets the signed-in person say what they thought of a title: a rating, "didn't finish it" (alone or with a rating),
 * or that they haven't seen it. Search uses what they say. "Haven't seen it" saves nothing: it only takes back an
 * earlier answer. Only render it for a signed-in person.
 */
export function ReactionPicker({
  titleId,
  titleName,
  notSeen,
  onNotSeenChange,
}: ReactionPickerProps) {
  const { t } = useTranslation()
  const { state, isLoadError, isSaveError, setRating, setDidNotFinish, clear } =
    useTitleReaction(titleId)

  const options: RatingOption<Rating>[] = RATINGS.map((value) => ({
    value,
    label: t(`reactions.${value}`),
    icon: ICONS[value],
  }))

  return (
    <div className="flex flex-col gap-2">
      <RatingButtons
        aria-label={t('reactions.groupLabel', { title: titleName })}
        options={options}
        value={state?.rating ?? null}
        onValueChange={(rating) => {
          onNotSeenChange(false)
          setRating(rating)
        }}
        caption={
          state?.rating ? t(`reactions.${state.rating}`) : t('reactions.prompt')
        }
        disabled={!state}
      />
      <Checkbox
        label={t('reactions.didNotFinish')}
        checked={state?.didNotFinish ?? false}
        onCheckedChange={(checked) => {
          onNotSeenChange(false)
          setDidNotFinish(checked)
        }}
        disabled={!state}
      />
      <Toggle
        pressed={notSeen}
        onPressedChange={(pressed) => {
          onNotSeenChange(pressed)
          if (pressed && state && !isEmpty(state)) clear()
        }}
        disabled={!state}
      >
        {t('reactions.notSeen')}
      </Toggle>
      {isLoadError || isSaveError ? (
        <p role="alert" className="text-sm text-error-text">
          {isSaveError ? t('reactions.saveError') : t('reactions.loadError')}
        </p>
      ) : null}
    </div>
  )
}
