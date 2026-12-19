import { useEffect } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/card'
import { FormErrorSummary } from '@/components/field'
import { TextareaField } from '@/components/textarea-field'
import { ToggleGroupField } from '@/components/toggle-group-field'
import { useMoods } from '../hooks/use-moods'
import { useTranslatedResolver } from '@/lib/forms/use-translated-resolver'
import { useDayPeriod } from '@/lib/use-time-of-day'
import {
  findPicksSchema,
  NOTES_MAX_LENGTH,
  SUBTITLES,
  type FindPicksValues,
} from '../schemas'
import { queryFallback } from './query-fallback'
import { useOnboardingStore } from '../store'

type FindPicksFormProps = {
  /** The heading of the card. Defaults to the "today" or "tonight" wording for the time of day. */
  title?: string
  /** Added to the card, for example a shadow where it floats beside the pitch. */
  className?: string
  /** Called with valid answers. The draft is already saved, so the next step can read it. */
  onSubmit?: (values: FindPicksValues) => void
}

export function FindPicksForm({
  title,
  className,
  onSubmit,
}: FindPicksFormProps) {
  const { t } = useTranslation()
  const period = useDayPeriod()
  const draft = useOnboardingStore((state) => state.draft)
  const setDraft = useOnboardingStore((state) => state.setDraft)
  const moods = useMoods()
  const resolver = useTranslatedResolver<FindPicksValues>(findPicksSchema)

  const form = useForm<FindPicksValues>({
    resolver,
    defaultValues: draft,
  })

  // A saved answer can name a mood that has since been renamed or retired; drop it once the real list is known.
  const moodOptions = moods.data
  useEffect(() => {
    if (!moodOptions) return
    const known = new Set(moodOptions.map((option) => option.value))
    const chosen = form.getValues('moods')
    if (chosen.some((mood) => !known.has(mood)))
      form.setValue(
        'moods',
        chosen.filter((mood) => known.has(mood)),
      )
  }, [moodOptions, form])

  // Keep answers in the draft so they survive the sign-up step.
  const values = useWatch({ control: form.control })
  useEffect(() => {
    setDraft({
      moods: values.moods ?? [],
      subtitles: values.subtitles ?? 'any',
      notes: values.notes ?? '',
    })
  }, [values.moods, values.subtitles, values.notes, setDraft])

  const subtitles = values.subtitles ?? 'any'
  const subtitleOptions = SUBTITLES.map((value) => ({
    value,
    label: t(`onboarding.subtitles.${value}`),
  }))

  return (
    <Card className={className}>
      <CardHeader>
        <CardTitle className="text-3xl leading-tight font-extrabold tracking-tight">
          {title ?? t(`onboarding.title.${period}`)}
        </CardTitle>
      </CardHeader>
      <CardContent>
        <form
          noValidate
          className="flex flex-col gap-6"
          onSubmit={form.handleSubmit((submitted) => onSubmit?.(submitted))}
        >
          <ToggleGroupField
            control={form.control}
            name="moods"
            label={t('onboarding.moodLabel')}
            type="multiple"
            variant="pill"
            size="compact"
            options={moods.data ?? []}
            fallback={queryFallback(moods, {
              loading: t('onboarding.moodsLoading'),
              error: t('onboarding.moodsLoadError'),
              onRetry: () => void moods.refetch(),
            })}
          />

          <ToggleGroupField
            control={form.control}
            name="subtitles"
            label={t('onboarding.subtitlesLabel')}
            description={t(`onboarding.subtitlesHint.${subtitles}`)}
            type="single"
            variant="segmented"
            options={subtitleOptions}
            controlClassName="sm:w-fit"
          />

          <TextareaField
            control={form.control}
            name="notes"
            label={t('onboarding.notesLabel')}
            optionalText={t('onboarding.optional')}
            maxLength={NOTES_MAX_LENGTH}
            placeholder={t('onboarding.notesPlaceholder')}
          />

          <FormErrorSummary
            errors={form.formState.errors}
            title={t('onboarding.errorSummaryTitle')}
          />

          <Button type="submit" size="cta" fullWidth>
            {t('onboarding.submit')}
          </Button>
        </form>
      </CardContent>
    </Card>
  )
}
