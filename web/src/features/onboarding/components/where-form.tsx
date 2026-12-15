import { useEffect, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { useQuery } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { ChevronLeft } from 'lucide-react'
import { Button } from '@/components/button'
import { FormErrorSummary, FormField } from '@/components/field'
import { Link } from '@/components/link'
import { Select } from '@/components/select'
import { Separator } from '@/components/separator'
import { ToggleGroup } from '@/components/toggle-group'
import { useSaveServices } from '../api/mutations'
import { countriesQueryOptions } from '../api/queries'
import { useServiceOptions } from '../hooks/use-service-options'
import { useTranslatedResolver } from '../hooks/use-translated-resolver'
import type { WhereDefaults } from '../hooks/use-where-defaults'
import { whereYouWatchSchema, type WhereYouWatchValues } from '../schemas'
import { useWhereStore } from '../where-store'
import { LoadError } from './load-error'
import { ServiceSearch } from './service-search'

type WhereFormProps = { defaults: WhereDefaults }

export function WhereForm({ defaults }: WhereFormProps) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const setWhere = useWhereStore((state) => state.setWhere)
  const resolver =
    useTranslatedResolver<WhereYouWatchValues>(whereYouWatchSchema)
  const [guessed, setGuessed] = useState(defaults.guessed)

  const form = useForm<WhereYouWatchValues>({
    resolver,
    defaultValues: {
      homeCountry: defaults.homeCountry ?? '',
      serviceIds: defaults.serviceIds,
    },
  })
  const homeCountry = useWatch({ control: form.control, name: 'homeCountry' })
  const selected = useWatch({ control: form.control, name: 'serviceIds' })
  const country = homeCountry || null

  const countries = useQuery({
    ...countriesQueryOptions(),
    select: (list) =>
      list.map((item) => ({ value: item.code, label: item.name })),
  })
  const services = useServiceOptions(country)
  const save = useSaveServices()

  // Keep the answers so they survive a refresh or a trip to the previous step.
  useEffect(() => {
    setWhere({
      homeCountry: country,
      serviceIds: selected,
      countryGuessed: guessed,
    })
  }, [country, guessed, selected, setWhere])

  // When the list for a new country arrives, drop picks that aren't offered there.
  const byId = services.data?.byId
  useEffect(() => {
    if (!byId) return
    const current = form.getValues('serviceIds')
    const kept = current.filter((id) => byId.has(id))
    if (kept.length !== current.length) form.setValue('serviceIds', kept)
  }, [byId, form])

  const gridIds = new Set(services.data?.grid.map((option) => option.id))
  const selectedInGrid = selected.filter((id) => gridIds.has(id))
  const selectedOthers = selected.filter((id) => !gridIds.has(id))

  const saveServices = (request: WhereYouWatchValues) =>
    save.mutate(
      { body: request },
      { onSuccess: () => void navigate({ to: '/' }) },
    )

  const submitting = save.isPending
  const onSubmit = form.handleSubmit(saveServices)
  const onSkip = form.handleSubmit((submitted) =>
    saveServices({ ...submitted, serviceIds: [] }),
  )

  return (
    <form
      noValidate
      onSubmit={onSubmit}
      className="grid gap-x-12 gap-y-10 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.6fr)]"
    >
      <div className="flex flex-col gap-6">
        <Link
          to="/onboarding/account"
          className="inline-flex min-h-touch w-fit items-center gap-1 text-haze"
        >
          <ChevronLeft aria-hidden="true" className="size-5" />
          {t('onboarding.where.back')}
        </Link>

        <div className="flex flex-col gap-4">
          <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
            {t('onboarding.where.title')}
          </h1>
          <p className="text-lg text-haze">{t('onboarding.where.intro')}</p>
        </div>

        <FormField
          control={form.control}
          name="homeCountry"
          label={t('onboarding.where.countryLabel')}
          description={
            guessed ? t('onboarding.where.countryGuessed') : undefined
          }
        >
          {({ field, control }) => {
            if (countries.isPending) {
              return (
                <p className="text-sm text-haze" role="status">
                  {t('onboarding.where.loading')}
                </p>
              )
            }
            if (countries.isError) {
              return <LoadError onRetry={() => void countries.refetch()} />
            }
            return (
              <Select
                options={countries.data}
                value={field.value}
                onValueChange={(code) => {
                  field.onChange(code)
                  setGuessed(false)
                }}
                placeholder={t('onboarding.where.countryPlaceholder')}
                disabled={submitting}
                id={control.id}
                aria-invalid={control['aria-invalid']}
                aria-describedby={control['aria-describedby']}
              />
            )
          }}
        </FormField>

        <Separator />

        <div className="flex flex-col gap-3">
          <p aria-live="polite" className="font-semibold text-white">
            {t('onboarding.where.selectedCount', { count: selected.length })}
          </p>

          <FormErrorSummary
            errors={form.formState.errors}
            title={t('onboarding.where.errorSummaryTitle')}
          />

          <Button type="submit" size="cta" fullWidth disabled={submitting}>
            {submitting
              ? t('onboarding.where.saving')
              : t('onboarding.where.continue')}
          </Button>
          <Button
            type="button"
            variant="secondary"
            size="cta"
            fullWidth
            disabled={submitting}
            onClick={() => void onSkip()}
          >
            {t('onboarding.where.skip')}
          </Button>

          {save.isError ? (
            <div className="flex flex-wrap items-center gap-3" role="alert">
              <p className="text-sm text-error-text">
                {t('onboarding.where.saveError')}
              </p>
              <Button
                type="button"
                variant="secondary"
                disabled={submitting}
                onClick={() =>
                  save.mutate(save.variables, {
                    onSuccess: () => void navigate({ to: '/' }),
                  })
                }
              >
                {t('onboarding.where.saveRetry')}
              </Button>
            </div>
          ) : null}

          <p className="text-sm text-haze">{t('onboarding.where.skipNote')}</p>
        </div>
      </div>

      <div className="flex flex-col gap-4">
        <h2
          id="where-services-heading"
          className="text-2xl font-bold text-white"
        >
          {t('onboarding.where.servicesHeading')}
        </h2>

        {!country ? (
          <p className="text-haze">{t('onboarding.where.chooseCountry')}</p>
        ) : services.isError ? (
          <LoadError onRetry={() => void services.refetch()} />
        ) : !services.isSuccess ? (
          <p className="text-haze" role="status">
            {t('onboarding.where.loading')}
          </p>
        ) : services.data.byId.size === 0 ? (
          <p className="text-haze">{t('onboarding.where.noServices')}</p>
        ) : (
          <>
            <ToggleGroup
              type="multiple"
              variant="tile"
              options={services.data.grid}
              value={selectedInGrid.map(String)}
              onValueChange={(next) =>
                form.setValue('serviceIds', [
                  ...selectedOthers,
                  ...next.map(Number),
                ])
              }
              disabled={submitting}
              aria-labelledby="where-services-heading"
            />
            {services.data.others.length > 0 ? (
              <ServiceSearch
                options={services.data.others}
                value={selectedOthers.map(String)}
                onValueChange={(next) =>
                  form.setValue('serviceIds', [
                    ...selectedInGrid,
                    ...next.map(Number),
                  ])
                }
                disabled={submitting}
              />
            ) : null}
          </>
        )}

        <p className="text-sm text-haze">{t('onboarding.where.credit')}</p>
      </div>
    </form>
  )
}
