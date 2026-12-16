import type { WhereDraft } from './where-store'

export type WhereDefaults = {
  homeCountry: string | null
  serviceIds: number[]
  /** True when the country is our guess from the browser. */
  guessed: boolean
}

export const NO_WHERE_DEFAULTS: WhereDefaults = {
  homeCountry: null,
  serviceIds: [],
  guessed: false,
}

type ResolveInput = {
  /** This session's saved answers. */
  draft: WhereDraft
  /** The saved account, once loaded. */
  account?: { homeCountry?: string | null }
  /** The services saved on the account, once loaded. */
  myServices?: { serviceIds: readonly (number | string)[] }
  /** The country guessed from the browser languages, if it is a known one. */
  guess: string | null
  /** Whether the guessed country has at least one service. */
  guessHasServices: boolean
}

/**
 * Where the form starts. In order: this session's draft, the saved account, then the browser guess
 * (only if that country has at least one service), otherwise nothing.
 */
export function resolveWhereDefaults({
  draft,
  account,
  myServices,
  guess,
  guessHasServices,
}: ResolveInput): WhereDefaults {
  if (draft.homeCountry) {
    return {
      homeCountry: draft.homeCountry,
      serviceIds: draft.serviceIds,
      guessed: draft.countryGuessed,
    }
  }
  if (account?.homeCountry) {
    return {
      homeCountry: account.homeCountry,
      serviceIds: (myServices?.serviceIds ?? []).map(Number),
      guessed: false,
    }
  }
  if (guess && guessHasServices) {
    return { homeCountry: guess, serviceIds: [], guessed: true }
  }
  return NO_WHERE_DEFAULTS
}
