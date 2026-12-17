import { useQuery } from '@tanstack/react-query'
import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import { myServicesQueryOptions, servicesQueryOptions } from '../api/queries'
import { useWhereStore } from '../where-store'

export type OwnedService = {
  /** Such as "netflix", to match a title's `serviceSlugs`. */
  slug: string
  /** Translated when we have a name for it, otherwise the API's. */
  name: string
}

/**
 * The streaming services the signed-in person has. Empty while loading, so nothing is claimed as "on your
 * services" too early.
 */
export function useMyServices(): OwnedService[] {
  const { t } = useTranslation()
  const country = useWhereStore((s) => s.homeCountry)
  const mine = useQuery(myServicesQueryOptions())
  const offered = useQuery(servicesQueryOptions(country))

  return useMemo(() => {
    const ids = new Set((mine.data?.serviceIds ?? []).map(Number))
    return (offered.data ?? [])
      .filter((service) => ids.has(Number(service.serviceId)))
      .map((service) => ({
        slug: service.slug,
        name: t(`services.${service.slug}`, { defaultValue: service.name }),
      }))
  }, [mine.data, offered.data, t])
}
