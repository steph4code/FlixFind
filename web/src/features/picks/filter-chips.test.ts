import { describe, expect, it } from 'vitest'
import i18n from '@/lib/i18n'
import { DEFAULT_FILTERS } from '../onboarding/filters-store'
import { buildFilterChips } from './filter-chips'

const t = i18n.t.bind(i18n)
const base = {
  moodLabels: ['Cozy'],
  subtitles: 'any' as const,
  filters: DEFAULT_FILTERS,
  warningLabels: new Map([['sexual-violence', 'Sexual violence']]),
}

describe('buildFilterChips', () => {
  it('lists moods, subtitles and the kind, and skips "no limit"', () => {
    expect(buildFilterChips(base, t)).toEqual([
      'Cozy',
      'Subtitles are fine',
      'Shows and films',
    ])
  })

  it('adds viewers, the lowest rating and what is left out', () => {
    const chips = buildFilterChips(
      {
        ...base,
        filters: {
          ...DEFAULT_FILTERS,
          kind: 'tv',
          viewers: ['partner'],
          minRating: '7',
          leaveOut: ['sexual-violence', 'unknown'],
        },
      },
      t,
    )
    expect(chips).toEqual([
      'Cozy',
      'Subtitles are fine',
      'Shows only',
      'With a partner',
      'IMDb 7+',
      'No sexual violence',
      'No unknown',
    ])
  })
})
