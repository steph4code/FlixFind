import { useId, useState, type ReactNode } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { Label } from '@/components/label'
import { LoadError } from '@/components/load-error'
import { Select } from '@/components/select'
import { ToggleGroup } from '@/components/toggle-group'
import {
  countriesQueryOptions,
  queryFallback,
  ServiceSearch,
  servicesQueryOptions,
  useServiceOptions,
  type WhereYouWatchValues,
} from '../../onboarding'

type WhereFieldsProps = {
  value: WhereYouWatchValues
  onChange: (next: WhereYouWatchValues) => void
  /** Id of an error message to link to the services, when there is one. */
  describedBy?: string
  /** Shown under the services, before the JustWatch credit. For a save error. */
  footer?: ReactNode
}

const sorted = (ids: readonly number[]) => [...ids].sort((a, b) => a - b)

/**
 * The home country and the streaming services, as controlled fields. It only reports what the person chose;
 * whoever uses it decides when to save. Changing the country drops the services that country doesn't offer.
 */
export function WhereFields({
  value,
  onChange,
  describedBy,
  footer,
}: WhereFieldsProps) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const countryId = useId()
  const servicesHeadingId = useId()

  // The country the person picked. It runs ahead of `value` while that country's services load.
  const [chosen, setChosen] = useState(value.homeCountry)
  const [countryFailed, setCountryFailed] = useState(false)
  const [showAll, setShowAll] = useState(false)

  const countries = useQuery({
    ...countriesQueryOptions(),
    select: (list) =>
      list.map((item) => ({ value: item.code, label: item.name })),
  })
  const services = useServiceOptions(chosen || null)

  // A new country changes which services exist, so drop the ones it doesn't offer and report the
  // country with the services that are left in one change.
  const changeCountry = async (code: string) => {
    setChosen(code)
    setCountryFailed(false)
    try {
      const offered = await queryClient.fetchQuery(servicesQueryOptions(code))
      const offeredIds = new Set(offered.map((s) => Number(s.serviceId)))
      onChange({
        homeCountry: code,
        serviceIds: sorted(value.serviceIds.filter((id) => offeredIds.has(id))),
      })
    } catch {
      setCountryFailed(true)
    }
  }

  const changing = chosen !== value.homeCountry
  const selected = value.serviceIds
  const gridIds = new Set(services.data?.grid.map((option) => option.id))
  const selectedInGrid = selected.filter((id) => gridIds.has(id))
  const selectedOthers = selected.filter((id) => !gridIds.has(id))
  const setSelected = (ids: number[]) =>
    onChange({ ...value, serviceIds: sorted(ids) })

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
              aria-describedby={describedBy}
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
        {footer}
        <p className="text-sm text-haze">{t('credits.justwatch')}</p>
      </div>
    </>
  )
}
