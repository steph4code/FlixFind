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
import type { TitleCardDto } from '@/lib/api/generated/types.gen'

/** Renders a component inside a router (for Links) and a query client, with a stub for the filters page. */
export async function renderWithRouter(ui: ReactNode) {
  const root = createRootRoute({ component: () => ui })
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/filters',
        component: () => <p>Filters page</p>,
      }),
    ]),
    history: createMemoryHistory({ initialEntries: ['/'] }),
  })
  const client = new QueryClient()
  await router.load()
  return render(
    <QueryClientProvider client={client}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
}

export function makeTitle(
  id: number,
  overrides: Partial<TitleCardDto> = {},
): TitleCardDto {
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
    originCountry: id % 2 ? 'CA' : 'FR',
    serviceSlugs: ['netflix'],
    ...overrides,
  }
}
