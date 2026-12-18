import { useEffect } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { Trans, useTranslation } from 'react-i18next'
import { useNavigate } from '@tanstack/react-router'
import { ChevronLeft } from 'lucide-react'
import { Button } from '@/components/button'
import { Card, CardContent } from '@/components/card'
import { FormErrorSummary } from '@/components/field'
import { Link } from '@/components/link'
import { SelectField } from '@/components/select-field'
import { Separator } from '@/components/separator'
import type { ToggleGroupOption } from '@/components/toggle-group'
import { ToggleGroupField } from '@/components/toggle-group-field'
import { useTranslatedResolver } from '@/lib/forms/use-translated-resolver'
import { useSaveFilters } from '../api/mutations'
import {
  cleanFilters,
  filtersToRequest,
  normalizeViewers,
} from '../filters-rules'
import { useFiltersStore } from '../filters-store'
import type { FilterChoices } from '../hooks/use-filter-options'
import {
  filtersSchema,
  KINDS,
  VIEWERS,
  type FiltersValues,
  type Kind,
  type Viewer,
} from '../schemas'

type FiltersFormProps = {
  choices: FilterChoices
  /** Where the form starts: this session's answers, or the saved defaults. */
  defaults: FiltersValues
}

export function FiltersForm({ choices, defaults }: FiltersFormProps) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const setFilters = useFiltersStore((state) => state.setFilters)
  const clearFilters = useFiltersStore((state) => state.clearFilters)
  const resolver = useTranslatedResolver<FiltersValues>(filtersSchema)
  const save = useSaveFilters()

  const form = useForm<FiltersValues>({ resolver, defaultValues: defaults })
  const values = useWatch({ control: form.control }) as FiltersValues

  // Keep the answers so they survive a refresh or a trip to the previous step.
  useEffect(() => {
    setFilters(values)
  }, [values, setFilters])

  const kindOptions: ToggleGroupOption<Kind>[] = KINDS.map((kind) => ({
    value: kind,
    label: t(`onboarding.filters.kind.${kind}`),
  }))
  const viewerOptions: ToggleGroupOption<Viewer>[] = VIEWERS.map((viewer) => ({
    value: viewer,
    label: t(`onboarding.filters.viewer.${viewer}`),
  }))

  const kidsWatching = values.viewers.includes('kids')
  const moviesOnly = values.kind === 'movie'
  const leftOut = values.leaveOut.length
  const submitting = save.isPending

  // Kind, viewers and episodes stay in this session; only the rating, votes and warnings are saved.
  // Kind, the youngest viewer's age and episodes are sent with each search as hard filters (see picks/search-filters.ts).
  const saveFilters = (answers: FiltersValues) =>
    save.mutate(
      { body: filtersToRequest(answers) },
      { onSuccess: () => void navigate({ to: '/onboarding/taste' }) },
    )
  const onSubmit = form.handleSubmit((submitted) => {
    const cleaned = cleanFilters(submitted)
    setFilters(cleaned)
    saveFilters(cleaned)
  })
  const onSkip = () => {
    clearFilters()
    void navigate({ to: '/onboarding/taste' })
  }

  return (
    <form
      noValidate
      onSubmit={onSubmit}
      className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.1fr)_minmax(0,1fr)]"
    >
      {/* On a phone the buttons come after the cards; on a wide screen they sit under the intro. */}
      <div className="contents lg:row-span-2 lg:flex lg:flex-col lg:gap-6">
        <div className="order-1 flex flex-col gap-6 lg:order-none">
          <Link
            to="/onboarding/where-you-watch"
            className="inline-flex min-h-touch w-fit items-center gap-1 text-haze"
          >
            <ChevronLeft aria-hidden="true" className="size-5" />
            {t('onboarding.filters.back')}
          </Link>
          <div className="flex flex-col gap-4">
            <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
              {t('onboarding.filters.title')}
            </h1>
            <p className="text-lg text-haze">{t('onboarding.filters.intro')}</p>
          </div>
        </div>

        <div className="order-3 flex flex-col gap-3 lg:order-none">
          <Separator className="mb-3" />
          <FormErrorSummary
            errors={form.formState.errors}
            title={t('onboarding.filters.errorSummaryTitle')}
          />
          <Button type="submit" size="cta" fullWidth disabled={submitting}>
            {submitting
              ? t('onboarding.filters.saving')
              : t('onboarding.filters.continue')}
          </Button>
          <Button
            type="button"
            variant="secondary"
            size="cta"
            fullWidth
            disabled={submitting}
            onClick={onSkip}
          >
            {t('onboarding.filters.skip')}
          </Button>
          {save.isError ? (
            <div className="flex flex-wrap items-center gap-3" role="alert">
              <p className="text-sm text-error-text">
                {t('onboarding.filters.saveError')}
              </p>
              <Button
                type="button"
                variant="secondary"
                disabled={submitting}
                onClick={() => saveFilters(cleanFilters(values))}
              >
                {t('onboarding.filters.saveRetry')}
              </Button>
            </div>
          ) : null}
        </div>
      </div>

      <Card className="order-2 gap-0 py-6 lg:order-none">
        <CardContent className="flex flex-col gap-6 px-6">
          <ToggleGroupField
            control={form.control}
            name="kind"
            label={t('onboarding.filters.kindLabel')}
            type="single"
            variant="pill"
            options={kindOptions}
            disabled={submitting}
          />
          <ToggleGroupField
            control={form.control}
            name="viewers"
            label={t('onboarding.filters.viewersLabel')}
            type="multiple"
            variant="pill"
            options={viewerOptions}
            disabled={submitting}
            onValueChange={(next) =>
              form.setValue('viewers', normalizeViewers(next, values.viewers), {
                shouldValidate: form.formState.isSubmitted,
              })
            }
          />
          {kidsWatching ? (
            <div className="rounded-card border border-line bg-ink-deep p-4">
              <SelectField
                control={form.control}
                name="youngestViewer"
                label={t('onboarding.filters.youngestLabel')}
                description={t('onboarding.filters.youngestHint')}
                placeholder={t('onboarding.filters.youngestPlaceholder')}
                options={choices.ageBands}
                disabled={submitting}
              />
            </div>
          ) : null}
        </CardContent>
      </Card>

      <Card
        role="group"
        aria-labelledby="filters-quality-heading"
        className="order-2 gap-0 py-6 lg:order-none"
      >
        <CardContent className="flex flex-col gap-6 px-6">
          <div className="flex flex-col gap-1">
            <h2
              id="filters-quality-heading"
              className="text-xl font-bold text-white"
            >
              {t('onboarding.filters.qualityHeading')}
            </h2>
            <p className="text-sm text-haze">
              {t('onboarding.filters.qualityIntro')}
            </p>
          </div>
          <ToggleGroupField
            control={form.control}
            name="minRating"
            label={t('onboarding.filters.ratingLabel')}
            type="single"
            variant="segmented"
            options={choices.ratings}
            disabled={submitting}
          />
          <ToggleGroupField
            control={form.control}
            name="minVotes"
            label={t('onboarding.filters.votesLabel')}
            description={t('onboarding.filters.votesHint')}
            type="single"
            variant="segmented"
            options={choices.votes}
            disabled={submitting}
          />
          <ToggleGroupField
            control={form.control}
            name="minEpisodes"
            label={t('onboarding.filters.episodesLabel')}
            description={
              moviesOnly
                ? t('onboarding.filters.episodesMoviesHint')
                : undefined
            }
            type="single"
            variant="segmented"
            options={choices.episodes}
            disabled={moviesOnly || submitting}
          />
          <p className="text-sm text-haze">
            <Trans
              i18nKey="onboarding.filters.imdbCredit"
              components={{
                imdb: (
                  <a
                    href="https://www.imdb.com"
                    target="_blank"
                    rel="noopener noreferrer"
                    className="underline underline-offset-4"
                  />
                ),
                sr: <span className="sr-only" />,
              }}
            />
          </p>
        </CardContent>
      </Card>

      <Card className="order-2 gap-0 py-6 lg:order-none lg:col-span-2">
        <CardContent className="flex flex-col gap-4 px-6">
          <ToggleGroupField
            control={form.control}
            name="leaveOut"
            label={
              <span className="text-xl font-bold text-white">
                {t('onboarding.filters.leaveOutHeading')}
              </span>
            }
            description={t('onboarding.filters.leaveOutHint')}
            type="multiple"
            variant="chip"
            options={choices.contentWarnings}
            disabled={submitting}
          />
          <p aria-live="polite" className="text-sm font-medium text-white">
            {leftOut === 0
              ? t('onboarding.filters.leftOutNone')
              : t('onboarding.filters.leftOutCount', { count: leftOut })}
          </p>
        </CardContent>
      </Card>
    </form>
  )
}
