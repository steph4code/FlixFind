import { describe, expect, it } from 'vitest'
import { filtersSchema, findPicksSchema, whereYouWatchSchema } from './schemas'

const valid = { moods: ['cozy'], subtitles: 'any' } as const

describe('findPicksSchema', () => {
  it('accepts a valid form without notes', () => {
    expect(findPicksSchema.safeParse(valid).success).toBe(true)
  })

  it('rejects an empty mood list with an i18n key', () => {
    const result = findPicksSchema.safeParse({ ...valid, moods: [] })
    expect(result.success).toBe(false)
    expect(result.error?.issues[0].message).toBe(
      'onboarding.errors.moodsRequired',
    )
  })

  it('accepts 280 characters of notes', () => {
    expect(
      findPicksSchema.safeParse({ ...valid, notes: 'a'.repeat(280) }).success,
    ).toBe(true)
  })

  it('rejects 281 characters of notes with an i18n key', () => {
    const result = findPicksSchema.safeParse({
      ...valid,
      notes: 'a'.repeat(281),
    })
    expect(result.success).toBe(false)
    expect(result.error?.issues[0].message).toBe(
      'onboarding.errors.notesTooLong',
    )
  })

  it('accepts any mood slug, since the API owns the list', () => {
    expect(
      findPicksSchema.safeParse({ ...valid, moods: ['heartwarming'] }).success,
    ).toBe(true)
  })

  it('rejects blank moods and unknown subtitle values', () => {
    expect(findPicksSchema.safeParse({ ...valid, moods: [''] }).success).toBe(
      false,
    )
    expect(
      findPicksSchema.safeParse({ ...valid, subtitles: 'french' }).success,
    ).toBe(false)
  })
})

describe('whereYouWatchSchema', () => {
  it('accepts a country with services', () => {
    expect(
      whereYouWatchSchema.safeParse({ homeCountry: 'US', serviceIds: [1, 2] })
        .success,
    ).toBe(true)
  })

  it('accepts a country with no services', () => {
    expect(
      whereYouWatchSchema.safeParse({ homeCountry: 'US', serviceIds: [] })
        .success,
    ).toBe(true)
  })

  it('requires a country, with an i18n key', () => {
    const result = whereYouWatchSchema.safeParse({
      homeCountry: '',
      serviceIds: [],
    })
    expect(result.success).toBe(false)
    expect(result.error?.issues[0].message).toBe(
      'onboarding.where.errors.countryRequired',
    )
  })
})

describe('filtersSchema', () => {
  const filters = {
    kind: 'either',
    viewers: [],
    youngestViewer: '',
    minRating: 'any',
    minVotes: 'any',
    minEpisodes: 'any',
    leaveOut: [],
  } as const

  it('accepts the defaults', () => {
    expect(filtersSchema.safeParse(filters).success).toBe(true)
  })

  it('needs no age when nobody young is watching', () => {
    expect(
      filtersSchema.safeParse({ ...filters, viewers: ['partner'] }).success,
    ).toBe(true)
  })

  it('needs the youngest viewer when kids are watching, with an i18n key on that field', () => {
    const result = filtersSchema.safeParse({
      ...filters,
      viewers: ['partner', 'kids'],
    })
    expect(result.success).toBe(false)
    expect(result.error?.issues[0].path).toEqual(['youngestViewer'])
    expect(result.error?.issues[0].message).toBe(
      'onboarding.filters.errors.ageRequired',
    )
  })

  it('accepts kids with an age', () => {
    expect(
      filtersSchema.safeParse({
        ...filters,
        viewers: ['kids'],
        youngestViewer: '7-9',
      }).success,
    ).toBe(true)
  })

  it('rejects an unknown kind or viewer', () => {
    expect(filtersSchema.safeParse({ ...filters, kind: 'game' }).success).toBe(
      false,
    )
    expect(
      filtersSchema.safeParse({ ...filters, viewers: ['pets'] }).success,
    ).toBe(false)
  })
})
