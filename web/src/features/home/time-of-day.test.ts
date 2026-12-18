import { describe, expect, it } from 'vitest'
import { timeOfDay } from './time-of-day'

const at = (hour: number, minute = 0) => new Date(2026, 11, 17, hour, minute)

describe('timeOfDay', () => {
  it('starts the morning at 5:00', () => {
    expect(timeOfDay(at(4, 59))).toBe('evening')
    expect(timeOfDay(at(5))).toBe('morning')
  })

  it('starts the afternoon at noon', () => {
    expect(timeOfDay(at(11, 59))).toBe('morning')
    expect(timeOfDay(at(12))).toBe('afternoon')
  })

  it('starts the evening at 17:00 and keeps it through the night', () => {
    expect(timeOfDay(at(16, 59))).toBe('afternoon')
    expect(timeOfDay(at(17))).toBe('evening')
    expect(timeOfDay(at(23, 59))).toBe('evening')
    expect(timeOfDay(at(0))).toBe('evening')
  })
})
