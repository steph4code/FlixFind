import type { TonightViewer } from './tonight-store'

/** What the search text is built from: the mood labels to show, the notes, and who is watching. */
export type SearchTextParts = {
  moodLabels: string[]
  notes: string
  /** Who is watching. Leave out for just the person. */
  viewer?: TonightViewer
}

// A tone hint for ranking and the why-lines. Show or movie, the kids' age, minimum episodes and subtitles are hard
// filters sent as request fields (see search-filters.ts), so none of them is said here.
const VIEWER_TEXT: Record<TonightViewer, string> = {
  solo: '',
  partner: 'to watch with my partner',
  friends: 'to watch with friends',
  kids: 'to watch with kids',
}

/** The one line sent to the search: moods, who is watching, then the person's notes. Empty parts are left out. */
export function buildSearchText({
  moodLabels,
  notes,
  viewer = 'solo',
}: SearchTextParts): string {
  return [
    moodLabels
      .map((label) => label.trim())
      .filter(Boolean)
      .join(', '),
    VIEWER_TEXT[viewer],
    notes.trim(),
  ]
    .filter(Boolean)
    .join(', ')
}
