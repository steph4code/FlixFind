import { z } from 'zod'
import { findPicksSchema } from '../onboarding'
import { KINDS, VIEWERS } from '../picks'

/** The answers for one night: the moods, subtitles and notes the signed-out form asks for, plus show or movie and who is watching. */
export const findTonightSchema = findPicksSchema.extend({
  kind: z.enum(KINDS),
  viewer: z.enum(VIEWERS),
})

export type FindTonightValues = z.infer<typeof findTonightSchema>
