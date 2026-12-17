import { describe, expect, it } from 'vitest'
import { countryName } from './country-name'

describe('countryName', () => {
  it('names a country from its code', () => {
    expect(countryName('KR', 'en')).toBe('South Korea')
    expect(countryName('US', 'en')).toBe('United States')
  })

  it('falls back to the code when it is not a region', () => {
    expect(countryName('not a code', 'en')).toBe('not a code')
  })
})
