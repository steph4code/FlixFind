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

  it('adds show or movie and who is watching after the moods', () => {
    expect(
      buildSearchText({
        moodLabels: ['Cozy'],
        notes: 'under 45 minutes',
        subtitles: 'any',
        kind: 'tv',
        viewer: 'kids',
      }),
    ).toBe('Cozy, TV shows, to watch with kids, under 45 minutes')
  })

  it('says nothing for either and just me', () => {
    expect(
      buildSearchText({
        moodLabels: ['Cozy'],
        notes: '',
        subtitles: 'any',
        kind: 'either',
        viewer: 'solo',
      }),
    ).toBe('Cozy')
  })
})
