import type { WatchlistTitleDto } from '@/lib/api/generated/types.gen'

export function makeSaved(
  id: number,
  overrides: Partial<WatchlistTitleDto> = {},
): WatchlistTitleDto {
  return {
    titleId: id,
    kind: 'tv',
    title: `Title ${id}`,
    year: 2016,
    posterPath: null,
    imdbRating: 8.2,
    imdbVotes: 1000,
    overview: `Overview ${id}`,
    tagline: `Tagline ${id}`,
    originCountry: 'CA',
    serviceSlugs: ['netflix'],
    addedAt: `2026-12-0${id}T10:00:00Z`,
    source: null,
    ...overrides,
  }
}

import { render } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import type { ReactNode } from 'react'

/** Renders a component inside a router (for Links, with a stub for the home page) and a query client. */
export async function renderWithRouter(
  ui: ReactNode,
  client = new QueryClient(),
) {
  const root = createRootRoute({ component: () => ui })
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({
        getParentRoute: () => root,
        path: '/',
        component: () => <p>Home</p>,
      }),
    ]),
    history: createMemoryHistory({ initialEntries: ['/'] }),
  })
  await router.load()
  return render(
    <QueryClientProvider client={client}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
}
