import type { OnboardingDraft } from '../onboarding'

/** What the search is built from: the mood labels to show, the notes, and the subtitles choice. */
export type SearchTextParts = {
  moodLabels: string[]
  notes: string
  subtitles: OnboardingDraft['subtitles']
}

/**
 * The one line sent to the search: moods, then the person's notes, then "in English" when they only want English
 * subtitles. Empty parts are left out.
 */
export function buildSearchText({
  moodLabels,
  notes,
  subtitles,
}: SearchTextParts): string {
  return [
    moodLabels
      .map((label) => label.trim())
      .filter(Boolean)
      .join(', '),
    notes.trim(),
    subtitles === 'english' ? 'in English' : '',
  ]
    .filter(Boolean)
    .join(', ')
}
