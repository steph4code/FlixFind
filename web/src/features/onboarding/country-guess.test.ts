import { describe, expect, it } from 'vitest'
import { guessCountry } from './country-guess'

const valid = new Set(['US', 'CA', 'GB'])

describe('guessCountry', () => {
  it('reads the region of a language tag', () => {
    expect(guessCountry(['en-US'], valid)).toBe('US')
  })

  it('uses the first tag that has a known region', () => {
    expect(guessCountry(['fr', 'fr-CA', 'en-GB'], valid)).toBe('CA')
  })

  it('returns null for a language with no region', () => {
    expect(guessCountry(['en'], valid)).toBeNull()
  })

  it('skips garbage tags', () => {
    expect(guessCountry(['not a tag!!', '', 'en-GB'], valid)).toBe('GB')
  })

  it('ignores a region that is not in the list', () => {
    expect(guessCountry(['en-NZ'], valid)).toBeNull()
  })

  it('returns null for an empty list', () => {
    expect(guessCountry([], valid)).toBeNull()
  })
})
