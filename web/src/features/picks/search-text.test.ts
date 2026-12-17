import { describe, expect, it } from 'vitest'
import { buildSearchText } from './search-text'

describe('buildSearchText', () => {
  it('joins moods, notes and the English choice', () => {
    expect(
      buildSearchText({
        moodLabels: ['Cozy', 'Mind-bending'],
        notes: 'korean thrillers',
        subtitles: 'english',
      }),
    ).toBe('Cozy, Mind-bending, korean thrillers, in English')
  })

  it('leaves out what is empty and trims', () => {
    expect(
      buildSearchText({
        moodLabels: [' Cozy ', ' '],
        notes: '  ',
        subtitles: 'any',
      }),
    ).toBe('Cozy')
  })

  it('is empty when nothing was chosen', () => {
    expect(
      buildSearchText({ moodLabels: [], notes: '', subtitles: 'any' }),
    ).toBe('')
  })

  it('still says "in English" on its own', () => {
    expect(
      buildSearchText({ moodLabels: [], notes: '', subtitles: 'english' }),
    ).toBe('in English')
  })
})
