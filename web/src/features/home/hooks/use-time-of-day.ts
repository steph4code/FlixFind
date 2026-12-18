import { useState } from 'react'
import { timeOfDay } from '../time-of-day'

/** Whether it is morning, afternoon or evening where the person is, read once when the page opens. */
export function useTimeOfDay() {
  const [now] = useState(() => timeOfDay(new Date()))
  return now
}
