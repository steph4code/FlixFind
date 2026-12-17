import { render, screen } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import { describe, expect, it, vi } from 'vitest'
import { SignedInLayout } from './signed-in-layout'

vi.mock('@/lib/auth/use-current-user', () => ({
  useCurrentUser: () => ({ data: { email: 'maya@example.com' } }),
  useSignOut: () => ({ mutate: vi.fn(), isPending: false }),
}))

describe('SignedInLayout', () => {
  it('shows the header above the page', async () => {
    const root = createRootRoute()
    const layout = createRoute({
      getParentRoute: () => root,
      id: '_app',
      component: SignedInLayout,
    })
    const page = createRoute({
      getParentRoute: () => layout,
      path: '/watchlist',
      component: () => <main>The page</main>,
    })
    const router = createRouter({
      routeTree: root.addChildren([layout.addChildren([page])]),
      history: createMemoryHistory({ initialEntries: ['/watchlist'] }),
    })
    await router.load()
    render(
      <QueryClientProvider client={new QueryClient()}>
        <RouterProvider router={router} />
      </QueryClientProvider>,
    )

    expect(
      await screen.findByRole('navigation', { name: 'Main' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('main')).toHaveTextContent('The page')
  })
})
