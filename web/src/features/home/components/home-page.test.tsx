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
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { useOnboardingStore, useWhereStore } from '../../onboarding'
import { HomePage } from './home-page'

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

vi.mock('@/lib/auth/token', () => ({
  getAccessToken: async () => 'test-token',
}))
vi.mock('@/lib/auth/use-current-user', () => ({
  useCurrentUser: () => ({
    data: { email: 'maya@example.com', signInMethod: 'password' },
    isPending: false,
  }),
  useSignOut: () => ({ mutate: vi.fn(), isPending: false }),
}))

const service = (serviceId: number, slug: string, name: string) => ({
  serviceId,
  slug,
  name,
  accessModel: 'subscription',
  logoPath: null,
})
const SERVICES = [
  service(1, 'netflix', 'Netflix'),
  service(2, 'max', 'Max'),
  service(3, 'peacock', 'Peacock'),
]

const title = (titleId: number, name: string, country: string) => ({
  titleId,
  kind: 'tv',
  title: name,
  year: 2017,
  posterPath: null,
  imdbRating: 8.7,
  imdbVotes: 5000,
  overview: 'An overview.',
  tagline: null,
  originCountry: country,
  serviceSlugs: ['netflix'],
  why: null,
})

const PAIRING = {
  pairingId: 1,
  reason: 'Missing kids and a puzzle that keeps folding in.',
  liked: {
    titleId: 10,
    kind: 'tv',
    name: 'Stranger Things',
    year: 2016,
    originCountry: 'US',
    posterPath: null,
  },
  recommended: title(11, 'Dark', 'DE'),
}

type Api = {
  subtitles: 'any' | 'english'
  pairings: unknown[]
}

let api: Api
let settingsSaves: unknown[]
let serviceSaves: unknown[]

const respond = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' },
  })

async function handle(request: Request) {
  const { pathname } = new URL(request.url)
  const put = request.method === 'PUT'
  switch (pathname) {
    case '/api/tags':
      return respond([
        { slug: 'cozy', label: 'Cozy & comforting' },
        { slug: 'mind-bending', label: 'Mind-bending' },
        { slug: 'laugh-out-loud', label: 'Laugh out loud' },
      ])
    case '/api/countries':
      return respond([{ code: 'US', name: 'United States' }])
    case '/api/streaming-services':
      return respond(SERVICES)
    case '/api/account':
      return respond({
        subtitles: api.subtitles,
        homeCountry: 'US',
        hasPreferences: true,
      })
    case '/api/account/services':
      if (put) {
        serviceSaves.push(await request.json())
        return respond({ serviceIds: [1] })
      }
      return respond({ serviceIds: [1, 2, 3] })
    case '/api/account/recommendation-settings':
      if (put) {
        const body = await request.json()
        settingsSaves.push(body)
        api.subtitles = body.subtitles
        return respond(body)
      }
      return respond({
        subtitles: api.subtitles,
        includeSeen: false,
        includeWatchlist: false,
        includeSurprises: true,
      })
    case '/api/pairings':
      return respond(api.pairings)
    case '/api/account/watchlist':
      return respond({ titleIds: [] })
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
        component: HomePage,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/find',
        component: () => <p>Find page</p>,
      }),
    ]),
    history: createMemoryHistory({ initialEntries: ['/'] }),
  })
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  })
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
}

/** Sets the clock to a time on a December day, without freezing timers. */
function setClock(hour: number) {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(new Date(2026, 11, 17, hour, 30))
}

beforeEach(() => {
  api = { subtitles: 'any', pairings: [PAIRING] }
  settingsSaves = []
  serviceSaves = []
  network.handler = handle
  sessionStorage.clear()
  useOnboardingStore.setState({
    draft: { moods: [], subtitles: 'any', notes: '' },
  })
  useWhereStore.setState({ homeCountry: 'US', serviceIds: [1, 2, 3] })
})

afterEach(() => {
  vi.useRealTimers()
})

describe('signed-in home', () => {
  it.each([
    [9, 'Good morning', 'What are we watching today?', "Find today's picks"],
    [14, 'Good afternoon', 'What are we watching today?', "Find today's picks"],
    [
      20,
      'Good evening',
      'What are we watching tonight?',
      "Find tonight's picks",
    ],
  ])('greets at %i:30 with "%s"', async (hour, greeting, headline, cta) => {
    setClock(hour)
    renderHome()

    expect(
      await screen.findByRole('heading', { level: 1, name: headline }),
    ).toBeInTheDocument()
    expect(screen.getByText(greeting)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: cta })).toHaveAttribute(
      'href',
      '/find',
    )
  })

  it('shows where the person watches and their subtitles choice', async () => {
    renderHome()
    expect(
      await screen.findByText(
        'Streaming on Netflix, Max, Peacock · Subtitles are fine',
      ),
    ).toBeInTheDocument()
  })

  it('keeps a note typed on the home page in the draft', async () => {
    const user = userEvent.setup()
    renderHome()
    await user.type(
      await screen.findByLabelText(/Anything else we should know\?/),
      'Like Severance',
    )
    expect(useOnboardingStore.getState().draft.notes).toBe('Like Severance')
  })

  it('keeps at most two moods, dropping the oldest', async () => {
    const user = userEvent.setup()
    renderHome()
    await user.click(await screen.findByRole('button', { name: /Cozy/ }))
    await user.click(screen.getByRole('button', { name: /Mind-bending/ }))
    await user.click(screen.getByRole('button', { name: /Laugh out loud/ }))

    expect(useOnboardingStore.getState().draft.moods).toEqual([
      'mind-bending',
      'laugh-out-loud',
    ])
  })
})

describe('"If you like…"', () => {
  it('shows each pair with why they match and where it streams', async () => {
    renderHome()
    const card = await screen.findByRole('article', {
      name: 'Stranger Things, then Dark',
    })

    expect(
      within(card).getByRole('heading', { name: 'Dark' }),
    ).toBeInTheDocument()
    expect(
      within(card).getByText(
        'Missing kids and a puzzle that keeps folding in.',
      ),
    ).toBeInTheDocument()
    expect(within(card).getByText('On Netflix')).toBeInTheDocument()
  })

  it('says a pair is not on their services when none carries it', async () => {
    api.pairings = [
      {
        ...PAIRING,
        recommended: { ...PAIRING.recommended, serviceSlugs: ['mubi'] },
      },
    ]
    renderHome()
    expect(await screen.findByText('Not on your services')).toBeVisible()
  })

  it('hides the whole row when there are no pairs', async () => {
    api.pairings = []
    renderHome()
    await screen.findByText(/Streaming on/)
    await waitFor(() =>
      expect(
        screen.queryByRole('heading', { name: 'If you like…' }),
      ).not.toBeInTheDocument(),
    )
  })
})

describe('"Where you watch" popup', () => {
  async function openPopup() {
    const user = userEvent.setup()
    renderHome()
    await user.click(await screen.findByRole('button', { name: 'Change' }))
    const dialog = await screen.findByRole('dialog', {
      name: 'Where you watch',
    })
    return { user, dialog }
  }

  it('saves the subtitles choice to the profile and updates the summary', async () => {
    const { user, dialog } = await openPopup()
    await user.click(
      await within(dialog).findByRole('radio', {
        name: 'English-language only',
      }),
    )
    await user.click(within(dialog).getByRole('button', { name: 'Save' }))

    await waitFor(() =>
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument(),
    )
    expect(settingsSaves).toEqual([
      expect.objectContaining({ subtitles: 'english' }),
    ])
    // Only subtitles changed, so the services are not saved again.
    expect(serviceSaves).toEqual([])
    expect(
      await screen.findByText(
        /Streaming on Netflix, Max, Peacock · English-language only/,
      ),
    ).toBeInTheDocument()
  })

  it('saves nothing when cancelled', async () => {
    const { user, dialog } = await openPopup()
    await user.click(
      await within(dialog).findByRole('radio', {
        name: 'English-language only',
      }),
    )
    await user.click(within(dialog).getByRole('button', { name: 'Cancel' }))

    await waitFor(() =>
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument(),
    )
    expect(settingsSaves).toEqual([])
    expect(serviceSaves).toEqual([])
    expect(screen.getByText(/Subtitles are fine/)).toBeInTheDocument()
  })
})
