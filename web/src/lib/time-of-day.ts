export type TimeOfDay = 'morning' | 'afternoon' | 'evening'

/** Morning is 5:00 to 11:59, afternoon 12:00 to 16:59, and everything after that, through the small hours, is evening. */
export function timeOfDay(date: Date): TimeOfDay {
  const hour = date.getHours()
  if (hour >= 5 && hour < 12) return 'morning'
  if (hour >= 12 && hour < 17) return 'afternoon'
  return 'evening'
}
