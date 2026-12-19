import { describe, expect, it } from 'vitest'
import { regionFromLocale } from './region'

describe('regionFromLocale', () => {
  it('reads the region of a language tag', () => {
    expect(regionFromLocale('en-GB')).toBe('GB')
    expect(regionFromLocale('pt-BR')).toBe('BR')
  })

  it('guesses the likeliest region when the tag has none', () => {
    expect(regionFromLocale('de')).toBe('DE')
  })

  it('gives nothing for a missing or invalid tag', () => {
    expect(regionFromLocale(undefined)).toBeUndefined()
    expect(regionFromLocale('not a locale')).toBeUndefined()
  })
})
