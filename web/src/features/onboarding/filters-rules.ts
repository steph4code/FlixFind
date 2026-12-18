import { ANY, type FiltersValues, type Viewer } from './schemas'

/**
 * The three answers that describe the person and are kept on their account. The rest are per run: they stay in this
 * session, and the picks feature sends kind, the youngest viewer's age and minimum episodes with each search.
 */
export type SavedFilters = {
  minRating: number | string | null
  minVotes: number | string | null
  leaveOut: readonly string[]
}

/** The form's starting point for those three answers when nothing from this session is kept. */
export type FilterDefaults = Pick<
  FiltersValues,
  'minRating' | 'minVotes' | 'leaveOut'
>

/** The values the quality bar offers, so a saved choice that was since removed can be dropped. */
export type OfferedLimits = {
  ratings: readonly string[]
  votes: readonly string[]
}

/**
 * Who's watching, after a change. "Just me" excludes the rest: picking it clears the others, and
 * picking anyone else clears it.
 */
export function normalizeViewers(
  next: readonly Viewer[],
  previous: readonly Viewer[],
): Viewer[] {
  if (!next.includes('solo') || next.length === 1) return [...next]
  return previous.includes('solo')
    ? next.filter((viewer) => viewer !== 'solo')
    : ['solo']
}

/** The account's saved defaults as form answers: no limit becomes "any". */
export function savedToFilters(
  saved: SavedFilters,
  offered?: OfferedLimits,
): FilterDefaults {
  const limit = (
    value: number | string | null,
    choices?: readonly string[],
  ) => {
    if (value === null) return ANY
    const text = String(value)
    return !choices || choices.includes(text) ? text : ANY
  }
  return {
    minRating: limit(saved.minRating, offered?.ratings),
    minVotes: limit(saved.minVotes, offered?.votes),
    leaveOut: [...saved.leaveOut],
  }
}

/** The answers worth keeping on the account: "any" becomes no limit. Kind, viewers and episodes are left out. */
export function filtersToRequest<T extends FilterDefaults>(
  values: T,
): {
  minRating: number | null
  minVotes: number | null
  leaveOut: string[]
} {
  const limit = (value: string) => (value === ANY ? null : Number(value))
  return {
    minRating: limit(values.minRating),
    minVotes: limit(values.minVotes),
    leaveOut: [...values.leaveOut],
  }
}

/**
 * Where the form starts. This session's answers win (so a refresh or a trip back keeps edits); with
 * none, the account's saved defaults fill the three that belong to the person; everything else starts
 * from the app defaults.
 */
export function resolveFiltersDefaults({
  draft,
  touched,
  saved,
  offered,
}: {
  draft: FiltersValues
  touched: boolean
  saved?: SavedFilters
  offered?: OfferedLimits
}): FiltersValues {
  if (touched || !saved) return draft
  return { ...draft, ...savedToFilters(saved, offered) }
}

/** What gets kept when the form is submitted: the age only counts while kids are watching. */
export function cleanFilters(values: FiltersValues): FiltersValues {
  return values.viewers.includes('kids')
    ? values
    : { ...values, youngestViewer: '' }
}
