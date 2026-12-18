import { useId, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { ToggleGroup } from '@/components/toggle-group'
import type { Subtitles } from '@/lib/api/generated/types.gen'
import { useSaveRecommendationSettings } from '../api/mutations'
import { recommendationSettingsQueryOptions } from '../api/queries'
import { useAutosave } from '../hooks/use-autosave'
import { SaveError } from './save-status'
import { SettingsSection } from './settings-section'

function LanguageControls({ saved }: { saved: Subtitles }) {
  const { t } = useTranslation()
  const errorId = useId()
  const [subtitles, setSubtitles] = useState<Subtitles>(saved)
  const mutation = useSaveRecommendationSettings()
  const values = { subtitles }

  const { status, retry } = useAutosave({
    section: 'language',
    values,
    // Only the subtitles change here. The other three settings are sent as they are saved.
    save: (next, handlers) => mutation.mutate(next, handlers),
  })

  return (
    <>
      <ToggleGroup
        type="single"
        variant="segmented"
        aria-label={t('settings.language.label')}
        aria-describedby={status === 'error' ? errorId : undefined}
        options={[
          { value: 'any', label: t('settings.language.any') },
          { value: 'english', label: t('settings.language.english') },
        ]}
        value={subtitles}
        onValueChange={setSubtitles}
        className="max-w-xl"
      />
      <SaveError id={errorId} status={status} onRetry={retry} />
    </>
  )
}

/** The default for subtitles. Saves the choice on its own, leaving the other recommendation settings as they are. */
export function LanguageSection() {
  const { t } = useTranslation()
  const settings = useQuery(recommendationSettingsQueryOptions())
  return (
    <SettingsSection
      id="language"
      title={t('settings.language.title')}
      description={t('settings.language.description')}
      queries={[settings]}
    >
      {settings.data ? (
        <LanguageControls saved={settings.data.subtitles} />
      ) : null}
    </SettingsSection>
  )
}
