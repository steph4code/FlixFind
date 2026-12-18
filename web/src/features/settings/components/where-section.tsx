import { useId, useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { Label } from '@/components/label'
import { LoadError } from '@/components/load-error'
import { Select } from '@/components/select'
import { ToggleGroup } from '@/components/toggle-group'
import {
  accountQueryOptions,
  countriesQueryOptions,
  myServicesQueryOptions,
  queryFallback,
  ServiceSearch,
  servicesQueryOptions,
  useServiceOptions,
  useSaveServices,
  useWhereStore,
  whereYouWatchSchema,
  type WhereYouWatchValues,
} from '../../onboarding'
import { settingsSave } from '../api/mutations'
import { useAutosave } from '../hooks/use-autosave'
import { SaveError } from './save-status'
import { SettingsSection } from './settings-section'

type WhereControlsProps = {
  homeCountry: string
  serviceIds: number[]
}

const sorted = (ids: readonly number[]) => [...ids].sort((a, b) => a - b)

function WhereControls({ homeCountry, serviceIds }: WhereControlsProps) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const setWhere = useWhereStore((state) => state.setWhere)
  const countryId = useId()
  const servicesHeadingId = useId()
  const errorId = useId()

  // What is saved, and what gets saved next. The country and services always change together.
  const [values, setValues] = useState<WhereYouWatchValues>({
    homeCountry,
    serviceIds: sorted(serviceIds),
  })
  // The country the person picked. It runs ahead of `values` while that country's services load.
  const [chosen, setChosen] = useState(homeCountry)
  const [countryFailed, setCountryFailed] = useState(false)
  const [showAll, setShowAll] = useState(false)

  const countries = useQuery({
    ...countriesQueryOptions(),
    select: (list) =>
      list.map((item) => ({ value: item.code, label: item.name })),
  })
  const services = useServiceOptions(chosen || null)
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

  // A new country changes which services exist, so drop the ones it doesn't offer and save the
  // country with the services that are left in one request.
  const changeCountry = async (code: string) => {
    setChosen(code)
    setCountryFailed(false)
    try {
      const offered = await queryClient.fetchQuery(servicesQueryOptions(code))
      const offeredIds = new Set(offered.map((s) => Number(s.serviceId)))
      setValues((current) => ({
        homeCountry: code,
        serviceIds: current.serviceIds.filter((id) => offeredIds.has(id)),
      }))
    } catch {
      setCountryFailed(true)
    }
  }

  const changing = chosen !== values.homeCountry
  const selected = values.serviceIds
  const gridIds = new Set(services.data?.grid.map((option) => option.id))
  const selectedInGrid = selected.filter((id) => gridIds.has(id))
  const selectedOthers = selected.filter((id) => !gridIds.has(id))
  const setSelected = (ids: number[]) =>
    setValues((current) => ({ ...current, serviceIds: sorted(ids) }))

  const others = services.data?.others ?? []
  const allCount = (services.data?.grid.length ?? 0) + others.length
  const searchOpen = showAll || selectedOthers.length > 0

  return (
    <>
      <div className="flex max-w-md flex-col gap-2">
        <Label htmlFor={countryId}>{t('settings.where.countryLabel')}</Label>
        {countries.data ? (
          <Select
            id={countryId}
            options={countries.data}
            value={chosen || undefined}
            placeholder={t('settings.where.countryPlaceholder')}
            onValueChange={(code) => void changeCountry(code)}
          />
        ) : (
          queryFallback(countries, {
            loading: t('settings.loading'),
            error: t('settings.loadError'),
            onRetry: () => void countries.refetch(),
          })
        )}
      </div>

      <div className="flex flex-col gap-3">
        <h3
          id={servicesHeadingId}
          className="text-base font-semibold text-white"
        >
          {t('settings.where.servicesHeading')}
        </h3>
        {!chosen ? (
          <p className="text-haze">{t('settings.where.chooseCountry')}</p>
        ) : countryFailed || services.isError ? (
          <LoadError
            message={t('settings.loadError')}
            onRetry={() => void changeCountry(chosen)}
          />
        ) : !services.isSuccess || changing ? (
          <p className="text-haze" role="status">
            {t('settings.loading')}
          </p>
        ) : allCount === 0 ? (
          <p className="text-haze">{t('settings.where.noServices')}</p>
        ) : (
          <>
            <ToggleGroup
              type="multiple"
              variant="tile"
              options={services.data.grid}
              value={selectedInGrid.map(String)}
              onValueChange={(next) =>
                setSelected([...selectedOthers, ...next.map(Number)])
              }
              aria-labelledby={servicesHeadingId}
              aria-describedby={status === 'error' ? errorId : undefined}
            />
            {others.length > 0 ? (
              <>
                {selectedOthers.length === 0 ? (
                  <Button
                    type="button"
                    variant="secondary"
                    className="w-fit"
                    aria-expanded={searchOpen}
                    onClick={() => setShowAll((open) => !open)}
                  >
                    {showAll
                      ? t('settings.where.showFewer')
                      : t('settings.where.showAll', { count: allCount })}
                  </Button>
                ) : null}
                {searchOpen ? (
                  <ServiceSearch
                    options={others}
                    value={selectedOthers.map(String)}
                    onValueChange={(next) =>
                      setSelected([...selectedInGrid, ...next.map(Number)])
                    }
                  />
                ) : null}
              </>
            ) : null}
          </>
        )}
        <SaveError id={errorId} status={status} onRetry={retry} />
        <p className="text-sm text-haze">{t('credits.justwatch')}</p>
      </div>
    </>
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
