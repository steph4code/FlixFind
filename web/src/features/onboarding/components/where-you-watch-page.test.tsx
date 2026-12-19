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
import { DEFAULT_WHERE, useWhereStore } from '../where-store'
import { WhereYouWatchPage } from './where-you-watch-page'

// The generated API client keeps a reference to fetch when it is first imported, so install a fetch
// that hands every call to a per-test handler before any import runs.
const network = vi.hoisted(() => {
  // Request needs an absolute URL in the test environment.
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

type Service = {
  serviceId: number
  slug: string
  name: string
  accessModel: string
  logoPath: null
}

const service = (
  serviceId: number,
  name: string,
  accessModel = 'subscription',
): Service => ({
  serviceId,
  slug: name.toLowerCase().replace(/\W+/g, '-'),
  name,
  accessModel,
  logoPath: null,
})

// 12 for the grid, then 4 that can only be found with the search.
const US_SERVICES = [
  ...Array.from({ length: 12 }, (_, i) =>
    service(i + 1, `Stream ${i + 1}`, i === 0 ? 'freeWithAds' : 'subscription'),
  ),
  service(13, 'The Criterion Channel'),
  service(14, 'Fandango at Home', 'rentOrBuy'),
  service(15, 'Sundance Now'),
  service(16, 'Mubi'),
]
const GB_SERVICES = [US_SERVICES[0], US_SERVICES[1], service(101, 'Britbox')]

type Api = {
  countries: { code: string; name: string }[]
  services: Record<string, Service[] | 'error'>
  account: { homeCountry: string | null }
  /** Status the GET account answers with. */
  accountStatus: number
  mine: number[]
  /** Status the PUT answers with. */
  saveStatus: number
}

let api: Api
let saves: { homeCountry: string; serviceIds: number[] }[]

function respond(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' },
  })
}

async function handle(request: Request) {
  const url = new URL(request.url)
  if (url.pathname === '/api/countries') return respond(api.countries)
  if (url.pathname === '/api/streaming-services') {
    const list = api.services[url.searchParams.get('country') ?? '']
    return list === 'error' ? respond({}, 500) : respond(list ?? [])
  }
  if (url.pathname === '/api/account') {
    if (api.accountStatus !== 200) return respond({}, api.accountStatus)
    return respond({
      subtitles: 'any',
      hasPreferences: true,
      ...api.account,
    })
  }
  if (url.pathname === '/api/account/services') {
    if (request.method === 'PUT') {
      const body = await request.json()
      if (api.saveStatus === 200) saves.push(body)
      return respond({ serviceIds: body.serviceIds }, api.saveStatus)
    }
    return respond({ serviceIds: api.mine })
  }
  return respond({}, 404)
}

function setLanguages(languages: string[]) {
  Object.defineProperty(navigator, 'languages', {
    value: languages,
    configurable: true,
  })
}

function renderPage() {
  const root = createRootRoute()
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/filters',
        component: () => <p>Filters page</p>,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/where-you-watch',
        component: WhereYouWatchPage,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/sign-in',
        component: () => <p>Sign in page</p>,
      }),
    ]),
    history: createMemoryHistory({
      initialEntries: ['/onboarding/where-you-watch'],
    }),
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

const countrySelect = () => screen.findByRole('combobox', { name: 'Country' })
// A tile's name is its label followed directly by its subtitle ("Stream 1Free with ads").
const tile = (name: string) =>
  screen.getByRole('button', {
    name: new RegExp(`^${name}(Subscription|Free|Rent|$)`),
  })

async function chooseCountry(name: string) {
  await userEvent.click(await countrySelect())
  await userEvent.click(await screen.findByRole('option', { name }))
}

const realLanguages = Object.getOwnPropertyDescriptor(navigator, 'languages')

beforeEach(() => {
  sessionStorage.clear()
  useWhereStore.setState(DEFAULT_WHERE)
  saves = []
  api = {
    countries: [
      { code: 'FR', name: 'France' },
      { code: 'GB', name: 'United Kingdom' },
      { code: 'US', name: 'United States' },
    ],
    services: { US: US_SERVICES, GB: GB_SERVICES, FR: [] },
    account: { homeCountry: null },
    accountStatus: 200,
    mine: [],
    saveStatus: 200,
  }
  setLanguages(['en-US'])
  network.handler = handle
})

afterEach(() => {
  if (realLanguages)
    Object.defineProperty(navigator, 'languages', realLanguages)
})

describe('WhereYouWatchPage', () => {
  it('shows the current step and the page heading', async () => {
    renderPage()
    expect(
      await screen.findByRole('heading', { name: 'Where do you watch?' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('listitem', { current: 'step' })).toHaveTextContent(
      'Where you watch',
    )
  })

  it('pre-fills the country guessed from the browser and says so', async () => {
    renderPage()
    expect(await countrySelect()).toHaveTextContent('United States')
    expect(
      screen.getByText(
        "We guessed this from your browser. Change it if you're elsewhere.",
      ),
    ).toBeInTheDocument()
    expect(await screen.findByText('Stream 1')).toBeInTheDocument()
    expect(screen.getByText('Free with ads')).toBeInTheDocument()
  })

  it('stops saying it guessed once the person changes the country', async () => {
    renderPage()
    await chooseCountry('United Kingdom')
    expect(screen.queryByText(/We guessed this/)).not.toBeInTheDocument()
    expect(await screen.findByText('Britbox')).toBeInTheDocument()
  })

  it('prefers the saved country and services over the guess', async () => {
    api.account = { homeCountry: 'GB' }
    api.mine = [101]
    renderPage()
    expect(await countrySelect()).toHaveTextContent('United Kingdom')
    expect(screen.queryByText(/We guessed this/)).not.toBeInTheDocument()
    expect(await screen.findByText('1 service selected')).toBeInTheDocument()
    expect(
      await screen.findByRole('button', { name: /Britbox/ }),
    ).toHaveAttribute('aria-pressed', 'true')
  })

  it('leaves the country empty when the guess is unknown', async () => {
    setLanguages(['en-NZ', 'de'])
    renderPage()
    expect(await countrySelect()).toHaveTextContent('Choose your country')
    expect(screen.queryByText(/We guessed this/)).not.toBeInTheDocument()
    expect(
      screen.getByText(/Choose a country to see the services/),
    ).toBeInTheDocument()
  })

  it('leaves the country empty when the guessed country has no services', async () => {
    setLanguages(['fr-FR'])
    renderPage()
    expect(await countrySelect()).toHaveTextContent('Choose your country')
  })

  it('drops picks that are not offered in the new country', async () => {
    useWhereStore.setState({ homeCountry: 'US', serviceIds: [1, 3, 13] })
    renderPage()
    expect(await screen.findByText('3 services selected')).toBeInTheDocument()
    await chooseCountry('United Kingdom')
    // Only Stream 1 is also offered in the UK.
    expect(await screen.findByText('1 service selected')).toBeInTheDocument()
    expect(tile('Stream 1')).toHaveAttribute('aria-pressed', 'true')
  })

  it('filters the other services and announces the count', async () => {
    renderPage()
    await screen.findByText('Stream 1')
    expect(screen.queryByText('Sundance Now')).not.toBeInTheDocument()

    await userEvent.type(screen.getByLabelText("Don't see yours?"), 'an')
    expect(screen.getByText('3 services match “an”')).toBeInTheDocument()
    expect(tile('The Criterion Channel')).toBeInTheDocument()
    expect(tile('Fandango at Home')).toBeInTheDocument()
    expect(tile('Sundance Now')).toBeInTheDocument()
    expect(screen.queryByText('Mubi')).not.toBeInTheDocument()

    await userEvent.type(screen.getByLabelText("Don't see yours?"), 'zzz')
    expect(screen.getByText('No services match “anzzz”.')).toBeInTheDocument()
  })

  it('also finds services that are in the main grid', async () => {
    renderPage()
    await screen.findByText('Stream 1')
    await userEvent.type(screen.getByLabelText("Don't see yours?"), 'stream 3')

    expect(screen.getByText('1 service matches “stream 3”')).toBeInTheDocument()
    const tiles = screen.getAllByRole('button', { name: /Stream 3/ })
    expect(tiles).toHaveLength(2)
    await userEvent.click(tiles[1])
    expect(screen.getByText('1 service selected')).toBeInTheDocument()
    for (const match of screen.getAllByRole('button', { name: /Stream 3/ })) {
      expect(match).toHaveAttribute('aria-pressed', 'true')
    }
  })

  it('keeps a picked extra visible after the search is cleared', async () => {
    renderPage()
    await screen.findByText('Stream 1')
    const search = screen.getByLabelText("Don't see yours?")
    await userEvent.type(search, 'sundance')
    await userEvent.click(tile('Sundance Now'))
    await userEvent.clear(search)

    expect(tile('Sundance Now')).toHaveAttribute('aria-pressed', 'true')
    expect(screen.queryByText('Mubi')).not.toBeInTheDocument()
    expect(screen.getByText('1 service selected')).toBeInTheDocument()
  })

  it('saves the country and the picked services, then moves on', async () => {
    renderPage()
    await screen.findByText('Stream 1')
    await userEvent.click(tile('Stream 2'))
    await userEvent.type(screen.getByLabelText("Don't see yours?"), 'mubi')
    await userEvent.click(tile('Mubi'))
    await userEvent.click(screen.getByRole('button', { name: 'Continue' }))

    await screen.findByText('Filters page')
    expect(saves).toHaveLength(1)
    expect(saves[0].homeCountry).toBe('US')
    expect([...saves[0].serviceIds].sort((a, b) => a - b)).toEqual([2, 16])
  })

  it('saves the country with no services when skipping', async () => {
    renderPage()
    await screen.findByText('Stream 1')
    await userEvent.click(tile('Stream 2'))
    await userEvent.click(
      screen.getByRole('button', { name: "I'll add these later" }),
    )

    await screen.findByText('Filters page')
    expect(saves).toEqual([{ homeCountry: 'US', serviceIds: [] }])
  })

  it('asks for a country before saving', async () => {
    setLanguages(['en'])
    renderPage()
    await countrySelect()
    await userEvent.click(screen.getByRole('button', { name: 'Continue' }))

    const summary = await screen.findByText('Fix these before you continue')
    expect(
      within(summary.parentElement!).getByRole('link', {
        name: 'Choose your country.',
      }),
    ).toBeInTheDocument()
    expect(saves).toHaveLength(0)
  })

  it('shows a message and still lets people continue when a country has no services', async () => {
    setLanguages(['en'])
    renderPage()
    await chooseCountry('France')
    expect(
      await screen.findByText(/We don't have any streaming services/),
    ).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Continue' }))
    await screen.findByText('Filters page')
    expect(saves).toEqual([{ homeCountry: 'FR', serviceIds: [] }])
  })

  it('offers a retry when the services fail to load', async () => {
    api.services.US = 'error'
    useWhereStore.setState({ homeCountry: 'US' })
    renderPage()
    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent("We couldn't load this list.")

    api.services.US = US_SERVICES
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(await screen.findByText('Stream 1')).toBeInTheDocument()
  })

  it('offers a retry when the saved account cannot be read', async () => {
    api.accountStatus = 500
    renderPage()
    expect(await screen.findByRole('alert')).toHaveTextContent(
      "We couldn't load this list.",
    )
    expect(
      screen.queryByRole('combobox', { name: 'Country' }),
    ).not.toBeInTheDocument()

    api.accountStatus = 200
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(await countrySelect()).toBeInTheDocument()
  })

  it('shows a save error, keeps the picks and retries', async () => {
    api.saveStatus = 500
    renderPage()
    await screen.findByText('Stream 1')
    await userEvent.click(tile('Stream 2'))
    await userEvent.click(screen.getByRole('button', { name: 'Continue' }))

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent("We couldn't save your services.")
    expect(tile('Stream 2')).toHaveAttribute('aria-pressed', 'true')

    api.saveStatus = 200
    await userEvent.click(
      within(alert).getByRole('button', { name: 'Try again' }),
    )
    await screen.findByText('Filters page')
    expect(saves).toEqual([{ homeCountry: 'US', serviceIds: [2] }])
  })

  it('keeps the answers in the session for a return visit', async () => {
    renderPage()
    await screen.findByText('Stream 1')
    await userEvent.click(tile('Stream 2'))
    const stored = useWhereStore.getState()
    expect(stored.homeCountry).toBe('US')
    expect(stored.serviceIds).toEqual([2])
    expect(stored.countryGuessed).toBe(true)
  })
})
