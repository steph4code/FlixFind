import { describe, expect, it } from 'vitest'
import i18n from '@/lib/i18n'
import { DEFAULT_FILTERS } from '../onboarding/filters-store'
import { buildFilterChips } from './filter-chips'
import { buildSearchFilters } from './search-filters'
import { DEFAULT_TONIGHT } from './tonight-store'

const t = i18n.t.bind(i18n)
const warningLabels = new Map([['sexual-violence', 'Sexual violence']])

/** The chips for answers, built from the filters those same answers send. */
function chipsFor({
  tonight = DEFAULT_TONIGHT,
  filters = DEFAULT_FILTERS,
  subtitles = 'any' as 'any' | 'english',
} = {}) {
  return buildFilterChips(
    {
      moodLabels: ['Cozy'],
      searchFilters: buildSearchFilters({ tonight, filters, subtitles }),
      filters,
      warningLabels,
    },
    t,
  )
}

describe('buildFilterChips', () => {
  it('lists moods and subtitles, and skips "no limit"', () => {
    expect(chipsFor()).toEqual(['Cozy', 'Subtitles are fine'])
  })

  it('shows the kind that is sent, from tonight or the filters', () => {
    expect(
      chipsFor({ tonight: { ...DEFAULT_TONIGHT, kind: 'movie' } }),
    ).toContain('Films only')
    expect(chipsFor({ filters: { ...DEFAULT_FILTERS, kind: 'tv' } })).toContain(
      'Shows only',
    )
  })

  it('adds viewers, minimum episodes, the lowest rating and what is left out', () => {
    expect(
      chipsFor({
        filters: {
          ...DEFAULT_FILTERS,
          kind: 'tv',
          viewers: ['partner'],
          minEpisodes: '10',
          minRating: '7',
          leaveOut: ['sexual-violence', 'unknown'],
        },
      }),
    ).toEqual([
      'Cozy',
      'Subtitles are fine',
      'Shows only',
      'With a partner',
      '10+ episodes',
      'IMDb 7+',
      'No sexual violence',
      'No unknown',
    ])
  })

  it('shows the kids age band that is sent', () => {
    const chips = chipsFor({
      filters: {
        ...DEFAULT_FILTERS,
        viewers: ['kids'],
        youngestViewer: '7-9',
      },
    })
    expect(chips).toContain('Kids (7 to 9)')
    expect(chips).not.toContain('With kids')
  })

  it('says "all ages" when kids are watching and no age was chosen', () => {
    expect(
      chipsFor({ tonight: { ...DEFAULT_TONIGHT, viewer: 'kids' } }),
    ).toContain('Kids (all ages)')
  })

  it('shows no minimum episodes chip for films, where it is not sent', () => {
    const chips = chipsFor({
      tonight: { ...DEFAULT_TONIGHT, kind: 'movie' },
      filters: { ...DEFAULT_FILTERS, minEpisodes: '10' },
    })
    expect(chips).not.toContain('10+ episodes')
  })

  it('shows the English choice when it is sent', () => {
    expect(chipsFor({ subtitles: 'english' })).toContain(
      'English-language only',
    )
  })
})
