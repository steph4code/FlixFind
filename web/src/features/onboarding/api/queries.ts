import {
  getAccountOptions,
  getCountriesOptions,
  getFilterOptionsOptions,
  getMyServicesOptions,
  getStreamingServicesOptions,
  getTagsOptions,
} from '@/lib/api/generated/@tanstack/react-query.gen'

const MOOD_TAG_TYPE = 'mood'

// Reference lists change rarely; avoid refetching on every mount.
const LONG_STALE_TIME = 10 * 60 * 1000

/** The active mood tags, in the order the API says to show them. */
export const moodsQueryOptions = () => ({
  ...getTagsOptions({ query: { type: MOOD_TAG_TYPE } }),
  staleTime: LONG_STALE_TIME,
})

/** Every country, for the country select. */
export const countriesQueryOptions = () => ({
  ...getCountriesOptions(),
  staleTime: LONG_STALE_TIME,
})

/** The streaming services offered in a country, in the curated order. Waits until a country is chosen. */
export const servicesQueryOptions = (country: string | null) => ({
  ...getStreamingServicesOptions({ query: { country: country ?? undefined } }),
  staleTime: LONG_STALE_TIME,
  enabled: Boolean(country),
})

/** The signed-in person's account, for the saved home country. */
export const accountQueryOptions = () => getAccountOptions()

/** The streaming services the signed-in person saved. */
export const myServicesQueryOptions = () => getMyServicesOptions()

/** Every choice on the filters form (age bands, thresholds, content warnings) in one request. */
export const filterOptionsQueryOptions = () => ({
  ...getFilterOptionsOptions(),
  staleTime: LONG_STALE_TIME,
})
