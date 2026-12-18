import { useId, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import {
  accountQueryOptions,
  myServicesQueryOptions,
  useSaveServices,
  useWhereStore,
  whereYouWatchSchema,
  type WhereYouWatchValues,
} from '../../onboarding'
import { settingsSave } from '../api/mutations'
import { useAutosave } from '../hooks/use-autosave'
import { SaveError } from './save-status'
import { SettingsSection } from './settings-section'
import { WhereFields } from './where-fields'

type WhereControlsProps = {
  homeCountry: string
  serviceIds: number[]
}

function WhereControls({ homeCountry, serviceIds }: WhereControlsProps) {
  const setWhere = useWhereStore((state) => state.setWhere)
  const errorId = useId()

  // What is saved, and what gets saved next. The country and services always change together.
  const [values, setValues] = useState<WhereYouWatchValues>({
    homeCountry,
    serviceIds: [...serviceIds].sort((a, b) => a - b),
  })
  const mutation = useSaveServices(settingsSave('where'))

  const { status, retry } = useAutosave({
    section: 'where',
    values,
    save: (next, handlers) => {
      if (!whereYouWatchSchema.safeParse(next).success) return
      mutation.mutate(
        { body: next },
        {
          onSuccess: () => {
            setWhere({
              homeCountry: next.homeCountry,
              serviceIds: next.serviceIds,
              countryGuessed: false,
            })
            handlers.onSuccess()
          },
          onError: handlers.onError,
        },
      )
    },
  })

  return (
    <WhereFields
      value={values}
      onChange={setValues}
      describedBy={status === 'error' ? errorId : undefined}
      footer={<SaveError id={errorId} status={status} onRetry={retry} />}
    />
  )
}

/** The home country and the streaming services the person has. */
export function WhereSection() {
  const { t } = useTranslation()
  const account = useQuery(accountQueryOptions())
  const mine = useQuery(myServicesQueryOptions())
  return (
    <SettingsSection
      id="where"
      title={t('settings.where.title')}
      description={t('settings.where.description')}
      queries={[account, mine]}
    >
      {account.data && mine.data ? (
        <WhereControls
          homeCountry={account.data.homeCountry ?? ''}
          serviceIds={mine.data.serviceIds.map(Number)}
        />
      ) : null}
    </SettingsSection>
  )
}
