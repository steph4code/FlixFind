import { useQuery } from '@tanstack/react-query'
import { useCallback } from 'react'
import { useTranslation } from 'react-i18next'
import type { ToggleGroupOption } from '@/components/toggle-group'
import type { StreamingServiceDto } from '@/lib/api/generated/types.gen'
import { servicesQueryOptions } from '../api/queries'

/** How many services the main grid shows. The rest are found with the search. */
export const GRID_SIZE = 12

/** A service as a tile option. `value` is the id as a string, because toggle groups work with strings. */
export type ServiceOption = ToggleGroupOption<string> & { id: number }

export type ServiceOptions = {
  /** The first GRID_SIZE services, in the curated order. */
  grid: ServiceOption[]
  /** Every other service offered in the country, in the curated order. */
  others: ServiceOption[]
  byId: Map<number, ServiceOption>
}

/**
 * The streaming services offered in a country, ready for tiles. Names use the translation
 * `services.<slug>` when there is one, otherwise the English name from the API. The description is the
 * access model ("Subscription", "Free with ads"...).
 */
export function useServiceOptions(country: string | null) {
  const { t } = useTranslation()

  const select = useCallback(
    (services: StreamingServiceDto[]): ServiceOptions => {
      const options = services.map((service): ServiceOption => {
        const id = Number(service.serviceId)
        return {
          id,
          value: String(id),
          label: t(`services.${service.slug}`, { defaultValue: service.name }),
          description: t(`onboarding.where.access.${service.accessModel}`),
        }
      })
      return {
        grid: options.slice(0, GRID_SIZE),
        others: options.slice(GRID_SIZE),
        byId: new Map(options.map((option) => [option.id, option])),
      }
    },
    [t],
  )

  return useQuery({ ...servicesQueryOptions(country), select })
}
