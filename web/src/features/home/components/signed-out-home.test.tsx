import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useOnboardingStore } from '../../onboarding'
import { SignedOutHome } from './signed-out-home'

// The generated API client keeps a reference to fetch when it is first imported, so install a fetch
// that hands every call to a per-test handler before any import runs.
const network = vi.hoisted(() => {
  vi.stubEnv('VITE_API_URL', 'http://api.test')
  const state = {
    handler: (async () => new Response(null, { status: 404 })) as (
      request: Request,
    ) => Promise<Response>,
  }
  globalThis.fetch = ((request: Request) =>
    state.handler(request)) as typeof fetch
  return state
})

const respond = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' },
  })

const pairing = (
  id: number,
  liked: string,
  recommended: string,
  country: string,
) => ({
  pairingId: id,
  reason: `${recommended} feels like ${liked}.`,
  liked: {
    titleId: id * 10,
    kind: 'tv',
    name: liked,
    year: 2008,
    originCountry: 'US',
    posterPath: null,
  },
  recommended: {
    titleId: id * 10 + 1,
    kind: 'tv',
    title: recommended,
    year: 2014,
    posterPath: null,
    imdbRating: 8.7,
    imdbVotes: 5000,
    overview: 'An overview.',
    tagline: null,
    originCountry: country,
    serviceSlugs: [],
    why: null,
  },
})

const PAIRINGS = [
  pairing(1, 'Breaking Bad', 'Gomorrah', 'IT'),
  pairing(2, 'Gossip Girl', 'Elite', 'ES'),
  pairing(3, 'Game of Thrones', 'Kingdom', 'KR'),
]

let requested: string[]

async function handle(request: Request) {
  const { pathname } = new URL(request.url)
  requested.push(pathname)
  switch (pathname) {
    case '/api/tags':
      return respond([
        { slug: 'feel_good', label: 'Feel-good' },
        { slug: 'funny', label: 'Funny' },
      ])
    case '/api/pairings/featured':
      return respond(PAIRINGS)
  }
  return respond({}, 404)
}

function renderHome() {
  const root = createRootRoute()
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({
        getParentRoute: () => root,
        path: '/',
        component: SignedOutHome,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/account',
        component: () => <p>Account page</p>,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/sign-in',
        component: () => <p>Sign in page</p>,
      }),
    ]),
    history: createMemoryHistory({ initialEntries: ['/'] }),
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
  return router
}

/** Sets the clock to a time on a December day, without freezing timers. */
function setClock(hour: number) {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(new Date(2026, 11, 17, hour, 30))
}

beforeEach(() => {
  requested = []
  network.handler = handle
  sessionStorage.clear()
  useOnboardingStore.setState({
    draft: { moods: [], subtitles: 'any', notes: '' },
  })
})

afterEach(() => {
  vi.useRealTimers()
})

describe('signed-out home', () => {
  it('shows the logo, the pitch and the moods', async () => {
    renderHome()

    expect(
      await screen.findByRole('heading', {
        level: 1,
        name: /ran out of things/i,
      }),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: /go to the homepage/i }),
    ).toBeInTheDocument()
    expect(
      await screen.findByRole('button', { name: 'Feel-good' }),
    ).toBeInTheDocument()
  })

  it.each([
    [9, 'Find something great to watch today'],
    [14, 'Find something great to watch today'],
    [20, 'Find something great to watch tonight'],
  ])('at %i:30 the card asks "%s"', async (hour, heading) => {
    setClock(hour)
    renderHome()

    expect(await screen.findByText(heading)).toBeInTheDocument()
  })

  it('opens the sign-up page after the questions are answered', async () => {
    const router = renderHome()
    await userEvent.click(
      await screen.findByRole('button', { name: 'Feel-good' }),
    )
    await userEvent.click(
      screen.getByRole('button', {
        name: /create free account and get my picks/i,
      }),
    )

    await screen.findByText('Account page')
    expect(router.state.location.pathname).toBe('/onboarding/account')
    expect(useOnboardingStore.getState().draft.moods).toEqual(['feel_good'])
  })

  it('drops a saved mood that no longer exists', async () => {
    useOnboardingStore.setState({
      draft: { moods: ['cozy', 'funny'], subtitles: 'any', notes: '' },
    })
    renderHome()
    await screen.findByRole('button', { name: 'Funny' })

    await vi.waitFor(() =>
      expect(useOnboardingStore.getState().draft.moods).toEqual(['funny']),
    )
  })

  it('has a sign-in link in the top bar', async () => {
    const router = renderHome()
    const link = await within(await screen.findByRole('banner')).findByRole(
      'link',
      { name: 'Sign in' },
    )
    expect(screen.getAllByRole('link', { name: 'Sign in' })).toEqual([link])
    await userEvent.click(link)

    await screen.findByText('Sign in page')
    expect(router.state.location.pathname).toBe('/sign-in')
  })

  it('shows an example match and steps through the others with the dots', async () => {
    renderHome()
    const example = await screen.findByRole('region', {
      name: 'An example of a match',
    })

    expect(within(example).getByText('Breaking Bad?')).toBeInTheDocument()
    expect(
      within(example).getByText('Gomorrah', { selector: 'p' }),
    ).toBeInTheDocument()
    expect(within(example).getByText('Italy')).toBeInTheDocument()

    await userEvent.click(
      within(example).getByRole('button', { name: 'Show example 2 of 3' }),
    )

    expect(within(example).getByText('Gossip Girl?')).toBeInTheDocument()
    expect(
      within(example).getByText('Elite', { selector: 'p' }),
    ).toBeInTheDocument()
    expect(
      within(example).getByRole('button', { name: 'Show example 2 of 3' }),
    ).toHaveAttribute('aria-current', 'true')
  })

  it('lists the pairings with no save button, and asks for nothing that needs an account', async () => {
    renderHome()
    const row = await screen.findByRole('region', { name: 'If you liked…' })

    expect(await within(row).findAllByRole('article')).toHaveLength(3)
    expect(within(row).queryByText(/not on your services/i)).toBeNull()
    expect(requested).not.toContain('/api/pairings')
    expect(requested).not.toContain('/api/account')
    expect(within(row).queryByRole('button', { name: /save/i })).toBeNull()
    expect(within(row).queryByText(/create an account/i)).toBeNull()
    expect(screen.queryByText('Streaming data from JustWatch')).toBeNull()
  })

  it("shows one service that carries each pick, for the visitor's region", async () => {
    vi.spyOn(navigator, 'language', 'get').mockReturnValue('en-US')
    network.handler = async (request) => {
      const { pathname, searchParams } = new URL(request.url)
      if (pathname === '/api/pairings/featured')
        return respond(
          PAIRINGS.map((p) => ({
            ...p,
            recommended: { ...p.recommended, serviceSlugs: ['netflix'] },
          })),
        )
      if (
        pathname === '/api/streaming-services' &&
        searchParams.get('country') === 'US'
      )
        return respond([
          {
            serviceId: 1,
            slug: 'netflix',
            name: 'Netflix',
            accessModel: 'subscription',
            logoPath: null,
          },
        ])
      return handle(request)
    }
    renderHome()
    const row = await screen.findByRole('region', { name: 'If you liked…' })

    expect(await within(row).findAllByText('Netflix')).toHaveLength(3)
  })

  it('offers a way to the how-it-works section from the top bar', async () => {
    renderHome()
    expect(
      await screen.findByRole('link', { name: 'How it works' }),
    ).toHaveAttribute('href', expect.stringContaining('#how-it-works'))
    expect(
      screen.getByRole('region', { name: 'How it works' }),
    ).toBeInTheDocument()
  })
})
