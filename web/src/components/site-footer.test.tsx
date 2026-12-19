import { render, screen, within } from '@testing-library/react'
import {
  createMemoryHistory,
  createRootRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import { describe, expect, it } from 'vitest'
import { SiteFooter } from './site-footer'

async function renderFooter() {
  const router = createRouter({
    routeTree: createRootRoute({ component: SiteFooter }),
    history: createMemoryHistory({ initialEntries: ['/'] }),
  })
  await router.load()
  render(<RouterProvider router={router} />)
  return screen.findByRole('contentinfo')
}

describe('SiteFooter', () => {
  it('shows the credit TMDB requires, with a link to TMDB', async () => {
    const footer = await renderFooter()
    expect(footer).toHaveTextContent(
      'This product uses the TMDB (opens in a new tab) API but is not endorsed or certified by TMDB.',
    )
    expect(within(footer).getByRole('link', { name: /TMDB/ })).toHaveAttribute(
      'href',
      'https://www.themoviedb.org',
    )
  })

  it('shows the TMDB logo next to the credit', async () => {
    const footer = await renderFooter()
    expect(
      within(footer).getByRole('img', { name: 'The Movie Database (TMDB)' }),
    ).toHaveAttribute('src', '/tmdb-logo.svg')
  })

  it('shows the credit JustWatch requires', async () => {
    const footer = await renderFooter()
    expect(footer).toHaveTextContent('Streaming data from JustWatch')
    expect(
      within(footer).getByRole('link', { name: /JustWatch/ }),
    ).toHaveAttribute('href', 'https://www.justwatch.com')
  })

  it('shows the credit IMDb requires, with a link to IMDb', async () => {
    const footer = await renderFooter()
    expect(footer).toHaveTextContent(
      'Information courtesy of IMDb (https://www.imdb.com) (opens in a new tab). Used with permission.',
    )
    expect(within(footer).getByRole('link', { name: /IMDb/ })).toHaveAttribute(
      'href',
      'https://www.imdb.com',
    )
  })

  it('links to the information pages and shows the year', async () => {
    const footer = await renderFooter()
    for (const [name, href] of [
      ['About', '/about'],
      ['Privacy', '/privacy'],
      ['Terms', '/terms'],
      ['Contact', '/contact'],
    ])
      expect(within(footer).getByRole('link', { name })).toHaveAttribute(
        'href',
        href,
      )
    expect(footer).toHaveTextContent(`© ${new Date().getFullYear()} FlixFind`)
  })
})
