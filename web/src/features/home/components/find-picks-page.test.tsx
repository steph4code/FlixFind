import { render, screen } from '@testing-library/react'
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
import { useOnboardingStore, useWhereStore } from '../../onboarding'
import { useTonightStore } from '../../picks'
import { FindPicksPage } from './find-picks-page'

// The generated API client keeps a reference to fetch when it is first imported, so install a fetch
// that hands every call to a handler before any import runs.
vi.hoisted(() => {
  vi.stubEnv('VITE_API_URL', 'http://api.test')
  globalThis.fetch = (async (request: Request) => {
    const { pathname } = new URL(request.url)
    const json = (body: unknown) =>
      new Response(JSON.stringify(body), {
        status: 200,
        headers: { 'content-type': 'application/json' },
      })
    switch (pathname) {
      case '/api/tags':
        return json([
          { slug: 'cozy', label: 'Cozy & comforting' },
          { slug: 'mind-bending', label: 'Mind-bending' },
          { slug: 'laugh-out-loud', label: 'Laugh out loud' },
        ])
      case '/api/account':
        return json({
          subtitles: 'english',
          homeCountry: 'US',
          hasPreferences: true,
        })
      case '/api/countries':
        return json([{ code: 'US', name: 'United States' }])
      case '/api/streaming-services':
        return json([
          {
            serviceId: 1,
            slug: 'netflix',
            name: 'Netflix',
            accessModel: 'subscription',
            logoPath: null,
          },
        ])
      case '/api/account/services':
        return json({ serviceIds: [1] })
      case '/api/account/filters':
        return json({
          minRating: 7,
          minVotes: 1000,
          leaveOut: ['sexual-violence'],
        })
      case '/api/filter-options':
        return json({
          ageBands: [],
          minRatings: [],
          minVotes: [],
          minEpisodes: [],
          contentWarnings: [
            { slug: 'sexual-violence', label: 'Sexual violence' },
          ],
        })
      case '/api/account/recommendation-settings':
        return json({
          subtitles: 'english',
          includeSeen: false,
          includeWatchlist: false,
          includeSurprises: true,
        })
      case '/api/account/reactions':
        return json({
          reactions: Array.from({ length: 23 }, (_, i) => ({
            titleId: i + 1,
            rating: 'liked',
            didNotFinish: false,
            isFavorite: false,
          })),
        })
    }
    return new Response('{}', { status: 404 })
  }) as typeof fetch
})

vi.mock('@/lib/auth/token', () => ({
  getAccessToken: async () => 'test-token',
}))

function renderPage() {
  const root = createRootRoute()
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({
        getParentRoute: () => root,
        path: '/find',
        component: FindPicksPage,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/',
        component: () => <p>Home</p>,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/picks',
        component: () => <p>Picks page</p>,
      }),
    ]),
    history: createMemoryHistory({ initialEntries: ['/find'] }),
  })
  render(
    <QueryClientProvider
      client={
        new QueryClient({ defaultOptions: { queries: { retry: false } } })
      }
    >
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
}

beforeEach(() => {
  sessionStorage.clear()
  useOnboardingStore.setState({
    draft: { moods: ['mind-bending'], subtitles: 'any', notes: '' },
  })
  useTonightStore.setState({ kind: 'either', viewer: 'solo' })
  useWhereStore.setState({ homeCountry: 'US', serviceIds: [1] })
})

describe('FindPicksPage', () => {
  it('starts from the mood chosen on the home page and the saved subtitles', async () => {
    renderPage()

    expect(
      await screen.findByRole('button', { name: /Mind-bending/ }),
    ).toHaveAttribute('aria-pressed', 'true')
    expect(
      screen.getByRole('radio', { name: 'English-language only' }),
    ).toBeChecked()
  })

  it('lists what the profile already supplies', async () => {
    renderPage()

    expect(await screen.findByText('Netflix')).toBeInTheDocument()
    expect(screen.getByText('IMDb 7+ with 1,000+ reviews')).toBeInTheDocument()
    expect(screen.getByText('Skip sexual violence')).toBeInTheDocument()
    expect(
      screen.getByText("23 ratings · no repeats of things you've seen"),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: 'Edit profile settings' }),
    ).toHaveAttribute('href', '/settings')
  })

  it('saves the answers for the picks screen and goes there', async () => {
    const user = userEvent.setup()
    renderPage()

    await user.click(await screen.findByRole('radio', { name: 'With kids' }))
    await user.click(screen.getByRole('radio', { name: 'Movie' }))
    await user.type(
      screen.getByRole('textbox', { name: /Anything else/ }),
      'under 100 minutes',
    )
    await user.click(screen.getByRole('button', { name: 'Show my 10 picks' }))

    expect(await screen.findByText('Picks page')).toBeInTheDocument()
    expect(useOnboardingStore.getState().draft).toEqual({
      moods: ['mind-bending'],
      subtitles: 'english',
      notes: 'under 100 minutes',
    })
    expect(useTonightStore.getState()).toMatchObject({
      kind: 'movie',
      viewer: 'kids',
    })
  })

  it('asks for a mood before it goes on', async () => {
    useOnboardingStore.setState({
      draft: { moods: [], subtitles: 'any', notes: '' },
    })
    const user = userEvent.setup()
    renderPage()

    await user.click(
      await screen.findByRole('button', { name: 'Show my 10 picks' }),
    )

    expect(
      await screen.findByText('Fix these before you continue'),
    ).toBeInTheDocument()
    expect(screen.queryByText('Picks page')).not.toBeInTheDocument()
  })
})
