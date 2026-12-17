import { describe, expect, it } from 'vitest'
import { countCountries } from './pick-meta'

describe('countCountries', () => {
  it('counts distinct countries', () => {
    expect(
      countCountries([
        { originCountry: 'CA' },
        { originCountry: 'FR' },
        { originCountry: 'CA' },
      ]),
    ).toBe(2)
  })
})
