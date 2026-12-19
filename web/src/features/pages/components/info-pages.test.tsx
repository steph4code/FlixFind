import { render, screen } from '@testing-library/react'
import {
  createMemoryHistory,
  createRootRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import { describe, expect, it } from 'vitest'
import { AboutPage } from './about-page'
import { ContactPage } from './contact-page'
import { PrivacyPage } from './privacy-page'
import { TermsPage } from './terms-page'

async function renderPage(Page: () => React.ReactNode) {
  const router = createRouter({
    routeTree: createRootRoute({ component: Page }),
    history: createMemoryHistory({ initialEntries: ['/'] }),
  })
  await router.load()
  render(<RouterProvider router={router} />)
}

describe('information pages', () => {
  it.each([
    ['About', AboutPage, 'About FlixFind'],
    ['Privacy', PrivacyPage, 'Privacy'],
    ['Terms', TermsPage, 'Terms'],
    ['Contact', ContactPage, 'Contact'],
  ])('the %s page has one heading', async (_name, Page, title) => {
    await renderPage(Page)
    expect(
      await screen.findByRole('heading', { level: 1, name: title }),
    ).toBeInTheDocument()
  })
})
