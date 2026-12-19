import { describe, expect, it } from 'vitest'
import { draftToPreferences } from './draft'

describe('draftToPreferences', () => {
  it('sends the subtitles choice and no country when none is saved', () => {
    expect(
      draftToPreferences({
        moods: ['cozy', 'dark'],
        subtitles: 'english',
        notes: ' something short ',
      }),
    ).toEqual({ subtitles: 'english', homeCountry: null })
  })

  it('sends the saved country back so it is not cleared', () => {
    expect(
      draftToPreferences({ moods: [], subtitles: 'any', notes: '' }, 'US'),
    ).toEqual({ subtitles: 'any', homeCountry: 'US' })
  })
})
