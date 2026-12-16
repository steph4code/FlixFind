import { describe, expect, it } from 'vitest'
import { resolveWhereDefaults } from './where-defaults'
import { DEFAULT_WHERE } from './where-store'

const base = { draft: DEFAULT_WHERE, guess: null, guessHasServices: false }

describe('resolveWhereDefaults', () => {
  it("uses this session's draft first", () => {
    expect(
      resolveWhereDefaults({
        ...base,
        draft: { homeCountry: 'GB', serviceIds: [4], countryGuessed: true },
        account: { homeCountry: 'US' },
        guess: 'NL',
        guessHasServices: true,
      }),
    ).toEqual({ homeCountry: 'GB', serviceIds: [4], guessed: true })
  })

  it('then uses the saved account and its services as numbers', () => {
    expect(
      resolveWhereDefaults({
        ...base,
        account: { homeCountry: 'GB' },
        myServices: { serviceIds: ['7', 8] },
        guess: 'NL',
        guessHasServices: true,
      }),
    ).toEqual({ homeCountry: 'GB', serviceIds: [7, 8], guessed: false })
  })

  it('then uses the browser guess when it has services', () => {
    expect(
      resolveWhereDefaults({
        ...base,
        account: { homeCountry: null },
        guess: 'US',
        guessHasServices: true,
      }),
    ).toEqual({ homeCountry: 'US', serviceIds: [], guessed: true })
  })

  it('ignores a guess that has no services', () => {
    expect(
      resolveWhereDefaults({ ...base, guess: 'US', guessHasServices: false }),
    ).toEqual({ homeCountry: null, serviceIds: [], guessed: false })
  })

  it('is empty when there is nothing to go on', () => {
    expect(resolveWhereDefaults(base)).toEqual({
      homeCountry: null,
      serviceIds: [],
      guessed: false,
    })
  })
})
