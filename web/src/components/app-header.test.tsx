import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AppHeader } from './app-header'

const auth = vi.hoisted(() => ({
  email: 'maya@example.com' as string | undefined,
  mutate: vi.fn(),
}))
vi.mock('@/lib/auth/use-current-user', () => ({
  useCurrentUser: () => ({ data: { email: auth.email } }),
  useSignOut: () => ({ mutate: auth.mutate, isPending: false }),
}))

async function renderHeader(path = '/') {
  const rootRoute = createRootRoute({ component: AppHeader })
  const paths = ['/', '/onboarding/taste', '/watchlist', '/settings', '/picks']
  const router = createRouter({
    routeTree: rootRoute.addChildren(
      paths.map((p) =>
        createRoute({ getParentRoute: () => rootRoute, path: p }),
      ),
    ),
    history: createMemoryHistory({ initialEntries: [path] }),
  })
  await router.load()
  render(
    <QueryClientProvider client={new QueryClient()}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
  return router
}

beforeEach(() => {
  auth.email = 'maya@example.com'
  auth.mutate.mockReset()
})

describe('AppHeader', () => {
  it('has the logo, the four page links and the avatar', async () => {
    await renderHeader()
    expect(
      await screen.findByRole('link', { name: 'FlixFind, go to the homepage' }),
    ).toBeInTheDocument()
    const nav = screen.getByRole('navigation', { name: 'Main' })
    expect(
      Array.from(nav.querySelectorAll('a')).map((a) => a.textContent),
    ).toEqual(['Home', 'Your taste', 'Watchlist', 'Settings'])
    expect(
      screen.getByRole('img', { name: 'Signed in as maya@example.com' }),
    ).toHaveTextContent('M')
  })

  it.each([
    ['/', 'Home'],
    ['/onboarding/taste', 'Your taste'],
    ['/watchlist', 'Watchlist'],
    ['/settings', 'Settings'],
  ])('marks only the current page at %s', async (path, name) => {
    await renderHeader(path)
    const current = await screen.findByRole('link', { name })
    expect(current).toHaveAttribute('aria-current', 'page')
    expect(
      within(screen.getByRole('navigation', { name: 'Main' }))
        .getAllByRole('link')
        .filter((a) => a.getAttribute('aria-current') === 'page'),
    ).toHaveLength(1)
  })

  it('shows the "Your picks" tab only on the picks page', async () => {
    await renderHeader('/picks')
    expect(
      await screen.findByRole('link', { name: 'Your picks' }),
    ).toHaveAttribute('aria-current', 'page')
    expect(screen.getByRole('link', { name: 'Home' })).not.toHaveAttribute(
      'aria-current',
    )
  })

  it('does not show the picks tab elsewhere', async () => {
    await renderHeader('/watchlist')
    await screen.findByRole('link', { name: 'Watchlist' })
    expect(screen.queryByRole('link', { name: 'Your picks' })).toBeNull()
  })

  it('signs out from the button', async () => {
    await renderHeader()
    await userEvent.click(
      await screen.findByRole('button', { name: 'Sign out' }),
    )
    await waitFor(() => expect(auth.mutate).toHaveBeenCalledTimes(1))
  })

  it('names the account generically without an email', async () => {
    auth.email = undefined
    await renderHeader()
    expect(
      await screen.findByRole('img', { name: 'Your account' }),
    ).toBeInTheDocument()
  })
})
