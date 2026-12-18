import { useId, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Switch } from '@/components/switch'
import type { RecommendationSettingsDto } from '@/lib/api/generated/types.gen'
import { useSaveRecommendationSettings } from '../api/mutations'
import { recommendationSettingsQueryOptions } from '../api/queries'
import { useAutosave } from '../hooks/use-autosave'
import { SaveError } from './save-status'
import { SettingsSection } from './settings-section'

type Toggles = Pick<
  RecommendationSettingsDto,
  'includeSeen' | 'includeWatchlist' | 'includeSurprises'
>

const ROWS: readonly { field: keyof Toggles; key: string }[] = [
  { field: 'includeSeen', key: 'seen' },
  { field: 'includeWatchlist', key: 'watchlist' },
  { field: 'includeSurprises', key: 'surprises' },
]

function RecommendationControls({ saved }: { saved: Toggles }) {
  const { t } = useTranslation()
  const errorId = useId()
  const [toggles, setToggles] = useState<Toggles>({
    includeSeen: saved.includeSeen,
    includeWatchlist: saved.includeWatchlist,
    includeSurprises: saved.includeSurprises,
  })
  // Shares its save scope with the Language section, which owns `subtitles`. The mutation merges
  // these three into the settings as they are when the save runs, so neither overwrites the other.
  const mutation = useSaveRecommendationSettings()

  const { status, retry } = useAutosave({
    section: 'recommendations',
    values: toggles,
    save: (next, handlers) => mutation.mutate(next, handlers),
  })

  return (
    <>
      <ul
        className="divide-y divide-line"
        aria-describedby={status === 'error' ? errorId : undefined}
      >
        {ROWS.map(({ field, key }) => (
          <li key={field}>
            <Switch
              label={t(`settings.recommendations.${key}.label`)}
              description={t(`settings.recommendations.${key}.description`)}
              checked={toggles[field]}
              onCheckedChange={(checked) =>
                setToggles((current) => ({ ...current, [field]: checked }))
              }
            />
          </li>
        ))}
      </ul>
      <SaveError id={errorId} status={status} onRetry={retry} />
    </>
  )
}

/** What recommendations may include. Each switch saves on its own, leaving the subtitles choice as it is. */
export function RecommendationsSection() {
  const { t } = useTranslation()
  const settings = useQuery(recommendationSettingsQueryOptions())
  return (
    <SettingsSection
      id="recommendations"
      title={t('settings.recommendations.title')}
      queries={[settings]}
    >
      {settings.data ? <RecommendationControls saved={settings.data} /> : null}
    </SettingsSection>
  )
}
