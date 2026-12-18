import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { SiteFooter } from './site-footer'

describe('SiteFooter', () => {
  it('shows the credit TMDB requires, with a link to TMDB', () => {
    render(<SiteFooter />)
    expect(screen.getByRole('contentinfo')).toHaveTextContent(
      'This product uses the TMDB (opens in a new tab) API but is not endorsed or certified by TMDB.',
    )
    expect(screen.getByRole('link', { name: /TMDB/ })).toHaveAttribute(
      'href',
      'https://www.themoviedb.org',
    )
  })
})
