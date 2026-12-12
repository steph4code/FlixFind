import { useEffect } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Info } from 'lucide-react'
import { Button } from '@/components/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/card'
import { FormErrorSummary, FormField } from '@/components/field'
import { Link } from '@/components/link'
import { Textarea } from '@/components/textarea'
import { ToggleGroup } from '@/components/toggle-group'
import { useMoods } from '../hooks/use-moods'
import { useTranslatedResolver } from '../hooks/use-translated-resolver'
import {
  findPicksSchema,
  NOTES_MAX_LENGTH,
  SUBTITLES,
  type FindPicksValues,
} from '../schemas'
import { useOnboardingStore } from '../store'

type FindPicksFormProps = {
  /** Called with valid answers. The draft is already saved; the sign-up step plugs in here later. */
  onSubmit?: (values: FindPicksValues) => void
}

export function FindPicksForm({ onSubmit }: FindPicksFormProps) {
  const { t } = useTranslation()
  const draft = useOnboardingStore((state) => state.draft)
  const setDraft = useOnboardingStore((state) => state.setDraft)
  const moods = useMoods()
  const resolver = useTranslatedResolver<FindPicksValues>(findPicksSchema)

  const form = useForm<FindPicksValues>({
    resolver,
    defaultValues: draft,
  })

  // Moods the API no longer offers are dropped from the store; mirror that in the form.
  useEffect(() => {
    if (form.getValues('moods').join() !== draft.moods.join()) {
      form.setValue('moods', draft.moods)
    }
  }, [draft.moods, form])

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
    <Card>
      <CardHeader>
        <CardTitle className="text-2xl font-semibold">
          {t('onboarding.title')}
        </CardTitle>
      </CardHeader>
      <CardContent>
        <form
          noValidate
          className="flex flex-col gap-6"
          onSubmit={form.handleSubmit((submitted) => onSubmit?.(submitted))}
        >
          <FormField
            control={form.control}
            name="moods"
            label={t('onboarding.moodLabel')}
          >
            {({ field, control }) => {
              if (moods.isPending) {
                return (
                  <p className="text-sm text-haze" role="status">
                    {t('onboarding.moodsLoading')}
                  </p>
                )
              }
              if (moods.isError) {
                return (
                  <div className="flex flex-wrap items-center gap-3">
                    <p className="text-sm text-error-text" role="alert">
                      {t('onboarding.moodsLoadError')}
                    </p>
                    <Button
                      type="button"
                      variant="secondary"
                      onClick={() => void moods.refetch()}
                    >
                      {t('onboarding.moodsRetry')}
                    </Button>
                  </div>
                )
              }
              return (
                <ToggleGroup
                  type="multiple"
                  variant="chip"
                  options={moods.data}
                  value={field.value}
                  onValueChange={field.onChange}
                  aria-labelledby={control.labelId}
                />
              )
            }}
          </FormField>

          <FormField
            control={form.control}
            name="subtitles"
            label={t('onboarding.subtitlesLabel')}
            description={t(`onboarding.subtitlesHint.${subtitles}`)}
          >
            {({ field, control }) => (
              <ToggleGroup
                type="single"
                variant="segmented"
                options={subtitleOptions}
                value={field.value}
                onValueChange={field.onChange}
                aria-labelledby={control.labelId}
                className="sm:w-fit"
              />
            )}
          </FormField>

          <FormField
            control={form.control}
            name="notes"
            label={t('onboarding.notesLabel')}
            optionalText={t('onboarding.optional')}
          >
            {({ field, control }) => (
              <Textarea
                name={field.name}
                ref={field.ref}
                onBlur={field.onBlur}
                onChange={field.onChange}
                value={field.value ?? ''}
                id={control.id}
                aria-invalid={control['aria-invalid']}
                aria-describedby={control['aria-describedby']}
                maxLength={NOTES_MAX_LENGTH}
                placeholder={t('onboarding.notesPlaceholder')}
              />
            )}
          </FormField>

          <p className="flex gap-3 rounded-field bg-ink-deep p-4 text-sm text-haze">
            <Info
              aria-hidden="true"
              className="mt-0.5 size-4 shrink-0 text-marigold"
            />
            {t('onboarding.accountNote')}
          </p>

          <FormErrorSummary
            errors={form.formState.errors}
            title={t('onboarding.errorSummaryTitle')}
          />

          <Button type="submit" size="cta" fullWidth>
            {t('onboarding.submit')}
          </Button>

          <p className="text-center text-sm text-haze">
            {t('onboarding.haveAccount')}{' '}
            <Link to="/sign-in" className="font-medium">
              {t('onboarding.signIn')}
            </Link>
          </p>
        </form>
      </CardContent>
    </Card>
  )
}
