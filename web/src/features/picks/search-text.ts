import type { OnboardingDraft } from '../onboarding'
import type { TonightKind, TonightViewer } from './tonight-store'

/** What the search is built from: the mood labels to show, the notes, and the subtitles choice. */
export type SearchTextParts = {
  moodLabels: string[]
  notes: string
  subtitles: OnboardingDraft['subtitles']
  /** Show or movie. Leave out for either. */
  kind?: TonightKind
  /** Who is watching. Leave out for just the person. */
  viewer?: TonightViewer
}

const KIND_TEXT: Record<TonightKind, string> = {
  either: '',
  tv: 'TV shows',
  movie: 'movies',
}

const VIEWER_TEXT: Record<TonightViewer, string> = {
  solo: '',
  partner: 'to watch with my partner',
  friends: 'to watch with friends',
  kids: 'to watch with kids',
}

/**
 * The one line sent to the search: moods, then show or movie, who is watching, the person's notes, and "in English"
 * when they only want English subtitles. Empty parts are left out.
 */
export function buildSearchText({
  moodLabels,
  notes,
  subtitles,
  kind = 'either',
  viewer = 'solo',
}: SearchTextParts): string {
  return [
    moodLabels
      .map((label) => label.trim())
      .filter(Boolean)
      .join(', '),
    KIND_TEXT[kind],
    VIEWER_TEXT[viewer],
    notes.trim(),
    subtitles === 'english' ? 'in English' : '',
  ]
    .filter(Boolean)
    .join(', ')
}
