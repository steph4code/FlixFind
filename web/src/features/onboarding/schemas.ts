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
