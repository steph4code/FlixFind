import { useId, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { ToggleGroup } from '@/components/toggle-group'
import type { MyFiltersDto } from '@/lib/api/generated/types.gen'
import {
  myFiltersQueryOptions,
  useFilterOptions,
  type FilterChoices,
} from '../../onboarding'
import { useSaveFilterSettings } from '../api/mutations'
import { useAutosave } from '../hooks/use-autosave'
import { SaveError } from './save-status'
import { SettingsSection } from './settings-section'

type WarningsControlsProps = {
  saved: MyFiltersDto
  choices: FilterChoices
}

function WarningsControls({ saved, choices }: WarningsControlsProps) {
  const { t } = useTranslation()
  const labelId = useId()
  const hintId = useId()
  const errorId = useId()
  const mutation = useSaveFilterSettings()

  // A warning that was removed from the list can't be shown, so it isn't kept as a choice.
  const [leaveOut, setLeaveOut] = useState(() =>
    saved.leaveOut.filter((slug) =>
      choices.contentWarnings.some((option) => option.value === slug),
    ),
  )

  const { status, retry } = useAutosave({
    section: 'warnings',
    values: leaveOut,
    // Only the warnings change here. The rating and votes are sent as they are saved.
    save: (next, handlers) => mutation.mutate({ leaveOut: next }, handlers),
  })

  return (
    <>
      <p id={labelId} className="font-medium text-white">
        {t('settings.warnings.label')}
      </p>
      <ToggleGroup
        type="multiple"
        variant="chip"
        aria-labelledby={labelId}
        aria-describedby={status === 'error' ? `${hintId} ${errorId}` : hintId}
        options={choices.contentWarnings}
        value={leaveOut}
        onValueChange={setLeaveOut}
      />
      <p id={hintId} className="text-sm text-haze">
        {t('settings.warnings.hint')}
      </p>
      <SaveError id={errorId} status={status} onRetry={retry} />
    </>
  )
}

/** The content warnings to leave out of every recommendation. */
export function WarningsSection() {
  const { t } = useTranslation()
  const saved = useQuery(myFiltersQueryOptions())
  const choices = useFilterOptions()
  return (
    <SettingsSection
      id="warnings"
      title={t('settings.warnings.title')}
      description={t('settings.warnings.description')}
      queries={[saved, choices]}
    >
      {saved.data && choices.data ? (
        <WarningsControls saved={saved.data} choices={choices.data} />
      ) : null}
    </SettingsSection>
  )
}
