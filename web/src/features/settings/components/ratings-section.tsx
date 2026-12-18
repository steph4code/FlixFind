import { useId, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Trans, useTranslation } from 'react-i18next'
import { Label } from '@/components/label'
import { Select } from '@/components/select'
import { Slider, type SliderOption } from '@/components/slider'
import {
  ANY,
  myFiltersQueryOptions,
  savedToFilters,
  useFilterOptions,
  type FilterChoices,
} from '../../onboarding'
import type { MyFiltersDto } from '@/lib/api/generated/types.gen'
import { useSaveFilterSettings } from '../api/mutations'
import { DEBOUNCE_MS, useAutosave } from '../hooks/use-autosave'
import { SaveError } from './save-status'
import { SettingsSection } from './settings-section'

type RatingsControlsProps = {
  saved: MyFiltersDto
  choices: FilterChoices
}

function RatingsControls({ saved, choices }: RatingsControlsProps) {
  const { t } = useTranslation()
  const ratingLabelId = useId()
  const votesId = useId()
  const hintId = useId()
  const errorId = useId()
  const mutation = useSaveFilterSettings()

  const [values, setValues] = useState(() => {
    const start = savedToFilters(saved, {
      ratings: choices.ratings.map((option) => option.value),
      votes: choices.votes.map((option) => option.value),
    })
    return { minRating: start.minRating, minVotes: start.minVotes }
  })

  const { status, retry } = useAutosave({
    section: 'ratings',
    values,
    // The rating slider waits for the person to stop dragging; the votes select saves at once.
    debounceMs: (previous, next) =>
      previous.minRating !== next.minRating ? DEBOUNCE_MS : 0,
    // Only these two change here. The warnings are sent as they are saved.
    save: (next, handlers) => mutation.mutate(next, handlers),
  })

  const steps: SliderOption<string>[] = choices.ratings.map((option) => ({
    value: option.value,
    label: option.label,
    valueText:
      option.value === ANY
        ? option.label
        : t('settings.ratings.ratingValue', { value: Number(option.value) }),
  }))

  return (
    <>
      <div className="grid gap-6 sm:grid-cols-2 sm:gap-10">
        <div className="flex flex-col gap-2">
          <p id={ratingLabelId} className="text-[15px] font-medium text-white">
            {t('settings.ratings.ratingLabel')}
          </p>
          <Slider
            aria-labelledby={ratingLabelId}
            aria-describedby={status === 'error' ? errorId : undefined}
            options={steps}
            value={values.minRating}
            onValueChange={(minRating) =>
              setValues((current) => ({ ...current, minRating }))
            }
          />
        </div>
        <div className="flex flex-col gap-2">
          <Label htmlFor={votesId}>{t('settings.ratings.votesLabel')}</Label>
          <Select
            id={votesId}
            aria-describedby={status === 'error' ? errorId : undefined}
            options={choices.votes}
            value={values.minVotes}
            onValueChange={(minVotes) =>
              setValues((current) => ({ ...current, minVotes }))
            }
          />
        </div>
      </div>
      <p id={hintId} className="text-sm text-haze">
        {t('settings.ratings.votesHint')}
      </p>
      <SaveError id={errorId} status={status} onRetry={retry} />
      <p className="text-sm text-haze">
        <Trans
          i18nKey="credits.imdb"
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
    </>
  )
}

/** The lowest IMDb rating and fewest ratings to recommend. */
export function RatingsSection() {
  const { t } = useTranslation()
  const saved = useQuery(myFiltersQueryOptions())
  const choices = useFilterOptions()
  return (
    <SettingsSection
      id="ratings"
      title={t('settings.ratings.title')}
      description={t('settings.ratings.description')}
      queries={[saved, choices]}
    >
      {saved.data && choices.data ? (
        <RatingsControls saved={saved.data} choices={choices.data} />
      ) : null}
    </SettingsSection>
  )
}
