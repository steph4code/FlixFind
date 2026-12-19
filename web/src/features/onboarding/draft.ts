import type { SavePreferencesRequest } from '@/lib/api/generated'
import type { OnboardingDraft } from './store'

/**
 * The part of the draft that is a standing preference, as the API wants it.
 * Moods and notes answer one recommendation run, so they stay in the draft.
 * The API replaces everything, so the country already saved must be sent back or it is cleared.
 */
export function draftToPreferences(
  draft: OnboardingDraft,
  homeCountry: string | null = null,
): SavePreferencesRequest {
  return { subtitles: draft.subtitles, homeCountry }
}
