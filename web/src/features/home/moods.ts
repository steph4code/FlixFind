/** How many moods a night can have. */
export const MAX_MOODS = 2

/** Keeps the most recent `max` choices, so choosing a third mood drops the oldest. */
export function limitMoods(moods: string[], max: number = MAX_MOODS): string[] {
  return moods.length > max ? moods.slice(moods.length - max) : moods
}
