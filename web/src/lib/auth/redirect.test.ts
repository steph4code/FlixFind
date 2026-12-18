import { describe, expect, it } from 'vitest'
import { safeRedirect } from './redirect'

describe('safeRedirect', () => {
  it('keeps paths on this site, including their search', () => {
    expect(safeRedirect('/watchlist')).toBe('/watchlist')
    expect(safeRedirect('/picks?kind=tv')).toBe('/picks?kind=tv')
  })

  it.each([
    undefined,
    '',
    'https://evil.example',
    '//evil.example',
    '/\\evil.example',
    'watchlist',
    '/sign-in',
    '/sign-in?redirect=%2Fpicks',
  ])('falls back to the home page for %s', (value) => {
    expect(safeRedirect(value)).toBe('/')
  })
})
