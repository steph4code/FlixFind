import { describe, expect, it } from 'vitest'
import { buildSearchText } from './search-text'

describe('buildSearchText', () => {
  it('joins moods and notes', () => {
    expect(
      buildSearchText({
        moodLabels: ['Cozy', 'Mind-bending'],
        notes: 'korean thrillers',
      }),
    ).toBe('Cozy, Mind-bending, korean thrillers')
  })

  it('leaves out what is empty and trims', () => {
    expect(buildSearchText({ moodLabels: [' Cozy ', ' '], notes: '  ' })).toBe(
      'Cozy',
    )
  })

  it('is empty when nothing was chosen', () => {
    expect(buildSearchText({ moodLabels: [], notes: '' })).toBe('')
  })

  it('adds who is watching after the moods, as a tone hint', () => {
    expect(
      buildSearchText({
        moodLabels: ['Cozy'],
        notes: 'under 45 minutes',
        viewer: 'kids',
      }),
    ).toBe('Cozy, to watch with kids, under 45 minutes')
  })

  it('says nothing for just me', () => {
    expect(
      buildSearchText({ moodLabels: ['Cozy'], notes: '', viewer: 'solo' }),
    ).toBe('Cozy')
  })

  it('never says show or movie, or English: those are sent as filters', () => {
    const text = buildSearchText({ moodLabels: ['Cozy'], notes: '' })
    expect(text).not.toMatch(/TV shows|movies|English/)
  })
})
