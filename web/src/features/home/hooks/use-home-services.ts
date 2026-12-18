import { useEffect } from 'react'
import { useQuery } from '@tanstack/react-query'
import {
  accountQueryOptions,
  useMyServices,
  useWhereStore,
} from '../../onboarding'

/**
 * The services the person has. The services list is looked up by home country, which another page may not have
 * filled in this session yet, so the saved country is copied into the store first.
 */
export function useHomeServices() {
  const account = useQuery(accountQueryOptions())
  const country = useWhereStore((s) => s.homeCountry)
  const setWhere = useWhereStore((s) => s.setWhere)
  const saved = account.data?.homeCountry

  useEffect(() => {
    if (!country && saved) setWhere({ homeCountry: saved })
  }, [country, saved, setWhere])

  return useMyServices()
}
