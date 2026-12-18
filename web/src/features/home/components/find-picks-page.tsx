import { useQuery } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { ChevronLeft } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { FormErrorSummary } from '@/components/field'
import { LoadError } from '@/components/load-error'
import { Link } from '@/components/link'
import { TextareaField } from '@/components/textarea-field'
import { ToggleGroupField } from '@/components/toggle-group-field'
import { useTranslatedResolver } from '@/lib/forms/use-translated-resolver'
import {
  accountQueryOptions,
  NOTES_MAX_LENGTH,
  queryFallback,
  SUBTITLES,
  useMoods,
  useOnboardingStore,
} from '../../onboarding'
import { KINDS, useTonightStore, VIEWERS } from '../../picks'
import { useTimeOfDay } from '../hooks/use-time-of-day'
import { limitMoods } from '../moods'
import { findTonightSchema, type FindTonightValues } from '../schemas'
import { ProfileCard } from './profile-card'

type FormProps = {
  /** What is saved for the account: the subtitles choice that tonight starts from. */
  savedSubtitles: FindTonightValues['subtitles']
}

function FindPicksFormBody({ savedSubtitles }: FormProps) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const period = useTimeOfDay() === 'evening' ? 'night' : 'day'
  const draft = useOnboardingStore((s) => s.draft)
  const setDraft = useOnboardingStore((s) => s.setDraft)
  const tonight = useTonightStore()
  const moods = useMoods()
  const resolver = useTranslatedResolver<FindTonightValues>(findTonightSchema)

  const form = useForm<FindTonightValues>({
    resolver,
    defaultValues: {
      moods: draft.moods,
      kind: tonight.kind,
      viewer: tonight.viewer,
      // Tonight starts from the saved choice; changing it here is for this search only.
      subtitles: savedSubtitles,
      notes: draft.notes,
    },
  })

  const onSubmit = form.handleSubmit((values) => {
    setDraft({
      moods: values.moods,
      subtitles: values.subtitles,
      notes: values.notes ?? '',
    })
    tonight.setTonight({ kind: values.kind, viewer: values.viewer })
    void navigate({ to: '/picks' })
  })

  return (
    <form
      noValidate
      onSubmit={onSubmit}
      className="grid gap-10 lg:grid-cols-[minmax(0,1fr)_22rem] lg:items-start"
    >
      <div className="flex flex-col gap-8">
        <ToggleGroupField
          control={form.control}
          name="moods"
          label={t('home.find.moodLabel')}
          description={t('home.find.moodHint')}
          type="multiple"
          variant="chip"
          options={moods.data ?? []}
          onValueChange={(next) => form.setValue('moods', limitMoods(next))}
          fallback={queryFallback(moods, {
            loading: t('onboarding.moodsLoading'),
            error: t('onboarding.moodsLoadError'),
            onRetry: () => void moods.refetch(),
          })}
        />

        <ToggleGroupField
          control={form.control}
          name="viewer"
          label={t('home.find.viewerLabel')}
          type="single"
          variant="chip"
          options={VIEWERS.map((value) => ({
            value,
            label: t(`home.find.viewer.${value}`),
          }))}
        />

        <div className="flex flex-col gap-8 sm:flex-row sm:flex-wrap">
          <ToggleGroupField
            control={form.control}
            name="kind"
            label={t('home.find.kindLabel')}
            type="single"
            variant="segmented"
            options={KINDS.map((value) => ({
              value,
              label: t(`home.find.kind.${value}`),
            }))}
          />
          <ToggleGroupField
            control={form.control}
            name="subtitles"
            label={t(`home.find.subtitlesLabel.${period}`)}
            type="single"
            variant="segmented"
            options={SUBTITLES.map((value) => ({
              value,
              label: t(`onboarding.subtitles.${value}`),
            }))}
          />
        </div>

        <TextareaField
          control={form.control}
          name="notes"
          label={t('home.find.notesLabel')}
          optionalText={t('onboarding.optional')}
          description={t('home.find.notesHint')}
          maxLength={NOTES_MAX_LENGTH}
          placeholder={t('home.find.notesPlaceholder')}
        />

        <FormErrorSummary
          errors={form.formState.errors}
          title={t('home.find.errorSummaryTitle')}
        />
      </div>

      <ProfileCard>
        <Button type="submit" size="cta" fullWidth>
          {t('home.find.submit')}
        </Button>
      </ProfileCard>
    </form>
  )
}

/** "Tonight's picks": the questions that change from one night to the next, beside what we already know from the profile. */
export function FindPicksPage() {
  const { t } = useTranslation()
  const period = useTimeOfDay() === 'evening' ? 'night' : 'day'
  const account = useQuery(accountQueryOptions())

  return (
    <main className="mx-auto flex max-w-6xl flex-col gap-8 px-6 py-10 lg:py-14">
      <Link
        to="/"
        className="inline-flex min-h-touch w-fit items-center gap-1 font-medium text-white no-underline hover:text-marigold"
      >
        <ChevronLeft aria-hidden="true" className="size-5" />
        {t('home.find.back')}
      </Link>

      <div className="flex flex-col gap-3">
        <h1 className="text-4xl font-extrabold tracking-tight text-white sm:text-5xl lg:text-6xl">
          {t(`home.find.title.${period}`)}
        </h1>
        <p className="text-lg text-haze">{t(`home.find.intro.${period}`)}</p>
      </div>

      {account.data ? (
        <FindPicksFormBody savedSubtitles={account.data.subtitles} />
      ) : account.isError ? (
        <LoadError
          message={t('home.find.profile.loadError')}
          onRetry={() => void account.refetch()}
        />
      ) : (
        <p className="text-haze" role="status">
          {t('home.find.profile.loading')}
        </p>
      )}
    </main>
  )
}
