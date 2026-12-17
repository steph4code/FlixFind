import { describe, expect, it } from 'vitest'
import i18n from '@/lib/i18n'
import { describeSource } from './source'

const t = i18n.t.bind(i18n)
const ctx = {
  t,
  language: 'en',
  titleName: (id: string) => (id === '7' ? 'Dark' : undefined),
}

describe('describeSource', () => {
  it('says nothing for no source or an unknown one', () => {
    expect(describeSource(null, ctx)).toBeNull()
    expect(describeSource('wat:1', ctx)).toBeNull()
    expect(describeSource('mood:', ctx)).toBeNull()
  })
  it('describes picks', () => {
    expect(describeSource('picks', ctx)).toBe('your picks')
  })
  it('names the liked title, or falls back', () => {
    expect(describeSource('liked:7', ctx)).toBe('because you liked Dark')
    expect(describeSource('liked:9', ctx)).toBe('because you liked a title')
  })
  it('translates a mood and a country', () => {
    expect(describeSource('mood:cozy', ctx)).toContain('mood')
    expect(describeSource('country:fr', ctx)).toBe('titles from France')
  })
})
