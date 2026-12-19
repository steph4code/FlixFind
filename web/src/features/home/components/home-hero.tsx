import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { Label } from '@/components/label'
import { Link } from '@/components/link'
import { Textarea } from '@/components/textarea'
import { ToggleGroup } from '@/components/toggle-group'
import {
  accountQueryOptions,
  NOTES_MAX_LENGTH,
  queryFallback,
  useMoods,
  useOnboardingStore,
} from '../../onboarding'
import { useHomeServices } from '../hooks/use-home-services'
import { useDayPeriod, useTimeOfDay } from '@/lib/use-time-of-day'
import { limitMoods } from '../moods'
import { WhereYouWatchDialog } from './where-you-watch-dialog'

/**
 * The top of the signed-in home: a greeting for the time of day, the question, a couple of mood chips, an optional note, the button
 * to the picks form, and where the person watches with a way to change it.
 */
export function HomeHero() {
  const { t } = useTranslation()
  const when = useTimeOfDay()
  const period = useDayPeriod()
  const moods = useMoods()
  const draftMoods = useOnboardingStore((s) => s.draft.moods)
  const draftNotes = useOnboardingStore((s) => s.draft.notes)
  const setDraft = useOnboardingStore((s) => s.setDraft)
  const account = useQuery(accountQueryOptions())
  const services = useHomeServices()
  const [whereOpen, setWhereOpen] = useState(false)

  const summary = [
    services.length > 0
      ? t('home.signedIn.services', {
          services: services.map((s) => s.name).join(', '),
        })
      : t('home.signedIn.noServices'),
    account.data
      ? t(`home.signedIn.subtitles.${account.data.subtitles}`)
      : null,
  ]
    .filter(Boolean)
    .join(' · ')

  return (
    <section
      aria-labelledby="home-headline"
      className="rounded-card border border-line bg-ink-raised p-6 sm:p-10 lg:p-12"
    >
      <p className="text-lg text-haze">{t(`home.signedIn.greeting.${when}`)}</p>
      <h1
        id="home-headline"
        className="mt-2 text-4xl leading-[1.05] font-extrabold tracking-tight text-white sm:text-5xl lg:text-6xl"
      >
        {t(`home.signedIn.headline.${period}`)}
      </h1>

      <div className="mt-8 flex flex-col gap-3">
        <h2 className="text-base font-semibold text-white">
          {t(`home.signedIn.moodsHeading.${period}`)}
        </h2>
        <ToggleGroup
          type="multiple"
          variant="chip"
          aria-label={t(`home.signedIn.moodsHeading.${period}`)}
          options={moods.data ?? []}
          value={draftMoods}
          onValueChange={(next) => setDraft({ moods: limitMoods(next) })}
        />
        {moods.data
          ? null
          : queryFallback(moods, {
              loading: t('onboarding.moodsLoading'),
              error: t('onboarding.moodsLoadError'),
              onRetry: () => void moods.refetch(),
            })}
      </div>

      <div className="mt-8 flex max-w-2xl flex-col gap-2">
        <Label htmlFor="home-notes" optionalText={t('onboarding.optional')}>
          {t('onboarding.notesLabel')}
        </Label>
        <Textarea
          id="home-notes"
          value={draftNotes}
          maxLength={NOTES_MAX_LENGTH}
          placeholder={t('onboarding.notesPlaceholder')}
          onChange={(event) => setDraft({ notes: event.target.value })}
        />
      </div>

      <div className="mt-8 flex flex-col gap-4 sm:flex-row sm:items-center">
        <Link to="/find" appearance="button" size="cta">
          {t(`home.signedIn.cta.${period}`)}
        </Link>
        <p className="flex flex-wrap items-center gap-x-2 text-sm text-haze">
          <span>{summary}</span>
          <Button
            type="button"
            variant="ghost"
            size="header"
            className="text-marigold underline underline-offset-4 hover:text-marigold-hover"
            onClick={() => setWhereOpen(true)}
          >
            {services.length > 0 || !account.data
              ? t('home.signedIn.change')
              : t('home.signedIn.setUp')}
          </Button>
        </p>
      </div>

      <WhereYouWatchDialog open={whereOpen} onOpenChange={setWhereOpen} />
    </section>
  )
}
