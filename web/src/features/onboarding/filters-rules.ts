import type { FiltersValues, Viewer } from './schemas'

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

/** What gets kept when the form is submitted: the age only counts while kids are watching. */
export function cleanFilters(values: FiltersValues): FiltersValues {
  return values.viewers.includes('kids')
    ? values
    : { ...values, youngestViewer: '' }
}
