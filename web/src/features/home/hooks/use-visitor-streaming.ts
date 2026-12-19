import { useQuery } from '@tanstack/react-query'
import type { PairingDto } from '@/lib/api/generated/types.gen'
import { servicesQueryOptions } from '../../onboarding'
import { featuredPairingsQueryOptions } from '../api/queries'
import { regionFromLocale } from '../region'

/**
 * The featured pairs for a visitor, with where each suggestion streams in the region their browser suggests.
 * `serviceNameFor` gives the first known service that carries the suggestion ("Netflix"), and `streamingFor` adds the
 * region ("Netflix · US"). Both give undefined when the region is unknown or no known service carries it.
 */
export function useVisitorStreaming() {
  const region = regionFromLocale(navigator.language)
  const pairings = useQuery(featuredPairingsQueryOptions(region))
  const services = useQuery(servicesQueryOptions(region ?? null))

  function serviceNameFor(pairing: PairingDto) {
    const names = new Map(services.data?.map((s) => [s.slug, s.name]))
    const slug = pairing.recommended.serviceSlugs.find((s) => names.has(s))
    return slug ? names.get(slug) : undefined
  }

  function streamingFor(pairing: PairingDto) {
    const name = serviceNameFor(pairing)
    return name && region ? `${name} · ${region}` : undefined
  }

  return { pairings, serviceNameFor, streamingFor }
}
