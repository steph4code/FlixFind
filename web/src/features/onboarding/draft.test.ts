import { describe, expect, it } from 'vitest'
import { draftToPreferences } from './draft'

describe('draftToPreferences', () => {
  it('sends only the subtitles choice', () => {
    expect(
      draftToPreferences({
        moods: ['cozy', 'dark'],
        subtitles: 'english',
        notes: ' something short ',
      }),
    ).toEqual({ subtitles: 'english' })
  })
})
