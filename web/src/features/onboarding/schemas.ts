import { z } from 'zod'

export const SUBTITLES = ['any', 'english'] as const

export const NOTES_MAX_LENGTH = 280

// Error messages are i18n keys; the form translates them with t().
export const findPicksSchema = z.object({
  // Moods are tag slugs from the API (tags are content, so the list isn't known at build time).
  moods: z.array(z.string().min(1)).min(1, 'onboarding.errors.moodsRequired'),
  subtitles: z.enum(SUBTITLES),
  notes: z
    .string()
    .max(NOTES_MAX_LENGTH, 'onboarding.errors.notesTooLong')
    .optional(),
})

export type FindPicksValues = z.infer<typeof findPicksSchema>
/** A mood's stable slug, such as "mind-bending". */
export type Mood = string
export type Subtitles = (typeof SUBTITLES)[number]

export const whereYouWatchSchema = z.object({
  homeCountry: z.string().min(1, 'onboarding.where.errors.countryRequired'),
  serviceIds: z.array(z.number()),
})

export type WhereYouWatchValues = z.infer<typeof whereYouWatchSchema>

export const KINDS = ['either', 'tv', 'movie'] as const
export const VIEWERS = ['solo', 'partner', 'friends', 'kids'] as const
/** The "no limit" choice on the quality bar. Other choices are numbers from the API, as text. */
export const ANY = 'any'

export type Kind = (typeof KINDS)[number]
export type Viewer = (typeof VIEWERS)[number]

// Choices from the API (age bands, thresholds, warnings) are strings here because that is what the
// toggle groups and the select hand back; the form's save will turn them into numbers.
export const filtersSchema = z
  .object({
    kind: z.enum(KINDS),
    viewers: z.array(z.enum(VIEWERS)),
    /** An age band slug. Empty until chosen; only needed when kids are watching. */
    youngestViewer: z.string(),
    minRating: z.string(),
    minVotes: z.string(),
    minEpisodes: z.string(),
    /** Content warning tag slugs to leave out. */
    leaveOut: z.array(z.string()),
  })
  .superRefine((values, ctx) => {
    if (values.viewers.includes('kids') && !values.youngestViewer) {
      ctx.addIssue({
        code: 'custom',
        path: ['youngestViewer'],
        message: 'onboarding.filters.errors.ageRequired',
      })
    }
  })

export type FiltersValues = z.infer<typeof filtersSchema>
