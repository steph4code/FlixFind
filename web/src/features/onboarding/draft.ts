import type { SavePreferencesRequest } from '@/lib/api/generated'
import type { OnboardingDraft } from './store'

/**
 * The part of the draft that is a standing preference, as the API wants it.
 * Moods and notes answer one recommendation run, so they stay in the draft.
 */
export function draftToPreferences(
  draft: OnboardingDraft,
): SavePreferencesRequest {
  return { subtitles: draft.subtitles }
}
