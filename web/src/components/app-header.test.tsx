import { render, screen } from '@testing-library/react'
import {
  createMemoryHistory,
  createRootRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import { describe, expect, it } from 'vitest'
import { AppHeader } from './app-header'

async function renderHeader(email?: string) {
  const router = createRouter({
    routeTree: createRootRoute({
      component: () => <AppHeader email={email} />,
    }),
    history: createMemoryHistory({ initialEntries: ['/'] }),
  })
  await router.load()
  return render(<RouterProvider router={router} />)
}

describe('AppHeader', () => {
  it('has the logo, a single "Your picks" tab and the avatar', async () => {
    await renderHeader('maya@example.com')
    expect(
      await screen.findByRole('link', { name: 'FlixFind, go to the homepage' }),
    ).toBeInTheDocument()
    const nav = screen.getByRole('navigation', { name: 'Main' })
    expect(nav.querySelectorAll('a')).toHaveLength(1)
    expect(screen.getByRole('link', { name: 'Your picks' })).toHaveAttribute(
      'aria-current',
      'page',
    )
    const avatar = screen.getByRole('img', {
      name: 'Signed in as maya@example.com',
    })
    expect(avatar).toHaveTextContent('M')
  })

  it('names the account generically without an email', async () => {
    await renderHeader()
    expect(
      await screen.findByRole('img', { name: 'Your account' }),
    ).toBeInTheDocument()
  })
})
