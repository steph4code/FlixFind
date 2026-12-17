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
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { DEFAULT_FILTERS, readFilters, useFiltersStore } from '../filters-store'
import { FiltersPage } from './filters-page'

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

const OPTIONS = {
  ageBands: [
    { slug: 'under-7', minAge: 0, maxAge: 6 },
    { slug: '7-9', minAge: 7, maxAge: 9 },
    { slug: '16-plus', minAge: 16, maxAge: null },
  ],
  minRatings: [6, 7, 8],
  minVotes: [1000, 10000, 100000],
  minEpisodes: [6, 10, 20],
  contentWarnings: [
    {
      slug: 'sexual-violence',
      label: 'Sexual violence',
    },
    { slug: 'drug-use', label: 'Drug use' },
    { slug: 'jump-scares', label: 'Jump scares' },
  ],
}

const NOTHING_SAVED = { minRating: null, minVotes: null, leaveOut: [] }

let optionsStatus: number
let saved: unknown
let savedStatus: number
let saveStatus: number
let saveRequests: unknown[]

function respond(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' },
  })
}

function renderPage() {
  const root = createRootRoute()
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/taste',
        component: () => <p>Taste page</p>,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/filters',
        component: FiltersPage,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/where-you-watch',
        component: () => <p>Where you watch page</p>,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/sign-in',
        component: () => <p>Sign in page</p>,
      }),
    ]),
    history: createMemoryHistory({ initialEntries: ['/onboarding/filters'] }),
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

const button = (name: string | RegExp) => screen.getByRole('button', { name })

// Single-choice groups (what you're up for, the quality bar) are radios; the rest are toggle buttons.
const radio = (name: string | RegExp) => screen.getByRole('radio', { name })

async function ready() {
  await screen.findByRole('heading', { name: 'Set your filters' })
}

beforeEach(() => {
  sessionStorage.clear()
  useFiltersStore.setState({ ...DEFAULT_FILTERS, touched: false })
  optionsStatus = 200
  saved = NOTHING_SAVED
  savedStatus = 200
  saveStatus = 200
  saveRequests = []
  network.handler = async (request) => {
    const { pathname } = new URL(request.url)
    if (pathname === '/api/filter-options')
      return respond(optionsStatus === 200 ? OPTIONS : {}, optionsStatus)
    if (pathname === '/api/account/filters' && request.method === 'GET')
      return respond(savedStatus === 200 ? saved : {}, savedStatus)
    if (pathname === '/api/account/filters' && request.method === 'PUT') {
      const body = await request.json()
      saveRequests.push(body)
      return respond(saveStatus === 200 ? body : {}, saveStatus)
    }
    return respond({}, 404)
  }
})

describe('FiltersPage', () => {
  it('shows the current step, the heading and every choice from the API', async () => {
    renderPage()
    await ready()

    expect(screen.getByRole('listitem', { current: 'step' })).toHaveTextContent(
      'Your filters',
    )
    for (const name of ['Either', 'TV shows', 'Movies'])
      expect(radio(name)).toBeInTheDocument()
    for (const name of ['Just me', 'With kids'])
      expect(button(name)).toBeInTheDocument()
    for (const name of [
      '6.0+',
      '7.0+',
      '8.0+',
      '1K+',
      '10K+',
      '100K+',
      '6+ eps',
      '20+ eps',
    ])
      expect(radio(name)).toBeInTheDocument()
    for (const name of ['Sexual violence', 'Drug use', 'Jump scares'])
      expect(button(name)).toHaveAttribute('aria-pressed', 'false')
  })

  it('starts on the defaults and leaves nothing out', async () => {
    renderPage()
    await ready()

    expect(radio('Either')).toHaveAttribute('aria-checked', 'true')
    expect(screen.getByText('Nothing left out')).toBeInTheDocument()
    expect(screen.queryByText('Youngest viewer')).not.toBeInTheDocument()
  })

  it('shows the youngest viewer only when kids are watching, and keeps the choice', async () => {
    renderPage()
    await ready()

    await userEvent.click(button('With kids'))
    const select = screen.getByRole('combobox', { name: 'Youngest viewer' })
    await userEvent.click(select)
    await userEvent.click(await screen.findByRole('option', { name: '7 to 9' }))

    await userEvent.click(button('With kids'))
    expect(screen.queryByText('Youngest viewer')).not.toBeInTheDocument()
    await userEvent.click(button('With kids'))
    expect(
      screen.getByRole('combobox', { name: 'Youngest viewer' }),
    ).toHaveTextContent('7 to 9')
  })

  it('lets partner, friends and kids be combined, and "Just me" stands alone', async () => {
    renderPage()
    await ready()

    await userEvent.click(button('With a partner'))
    await userEvent.click(button('With kids'))
    expect(button('With a partner')).toHaveAttribute('aria-pressed', 'true')
    expect(button('With kids')).toHaveAttribute('aria-pressed', 'true')

    await userEvent.click(button('Just me'))
    expect(button('Just me')).toHaveAttribute('aria-pressed', 'true')
    expect(button('With a partner')).toHaveAttribute('aria-pressed', 'false')
    expect(button('With kids')).toHaveAttribute('aria-pressed', 'false')

    await userEvent.click(button('With friends'))
    expect(button('Just me')).toHaveAttribute('aria-pressed', 'false')
    expect(button('With friends')).toHaveAttribute('aria-pressed', 'true')
  })

  it('turns off the series length for movies and says why', async () => {
    renderPage()
    await ready()
    expect(radio('10+ eps')).toBeEnabled()

    await userEvent.click(radio('Movies'))
    expect(radio('10+ eps')).toBeDisabled()
    expect(
      screen.getByText('This only applies to TV shows.'),
    ).toBeInTheDocument()

    await userEvent.click(radio('TV shows'))
    expect(radio('10+ eps')).toBeEnabled()
  })

  it('counts what is left out, announcing the change', async () => {
    renderPage()
    await ready()

    await userEvent.click(button('Sexual violence'))
    await userEvent.click(button('Drug use'))
    expect(screen.getByText('2 left out')).toHaveAttribute(
      'aria-live',
      'polite',
    )

    await userEvent.click(button('Drug use'))
    expect(screen.getByText('1 left out')).toBeInTheDocument()
  })

  it('credits IMDb with a link next to the ratings', async () => {
    renderPage()
    await ready()

    const link = screen.getByRole('link', {
      name: /IMDb \(https:\/\/www\.imdb\.com\)/,
    })
    expect(link).toHaveAttribute('href', 'https://www.imdb.com')
    expect(link.parentElement).toHaveTextContent(
      /Information courtesy of IMDb .* Used with permission\./,
    )
  })

  it('asks for the youngest viewer before continuing, linking to the field', async () => {
    renderPage()
    await ready()

    await userEvent.click(button('With kids'))
    await userEvent.click(button('Continue'))

    const summary = await screen.findByText('Fix these before you continue')
    expect(
      within(summary.parentElement!).getByRole('link', {
        name: "Choose the youngest viewer's age.",
      }),
    ).toBeInTheDocument()
    expect(screen.queryByText('Taste page')).not.toBeInTheDocument()
  })

  it('keeps the answers and moves on when continuing', async () => {
    renderPage()
    await ready()

    await userEvent.click(radio('TV shows'))
    await userEvent.click(button('With kids'))
    await userEvent.click(
      screen.getByRole('combobox', { name: 'Youngest viewer' }),
    )
    await userEvent.click(
      await screen.findByRole('option', { name: '16 and over' }),
    )
    await userEvent.click(radio('7.0+'))
    await userEvent.click(radio('1K+'))
    await userEvent.click(button('Jump scares'))
    await userEvent.click(button('Continue'))

    await screen.findByText('Taste page')
    expect(saveRequests).toEqual([
      { minRating: 7, minVotes: 1000, leaveOut: ['jump-scares'] },
    ])
    expect(readFilters()).toEqual({
      kind: 'tv',
      viewers: ['kids'],
      youngestViewer: '16-plus',
      minRating: '7',
      minVotes: '1000',
      minEpisodes: 'any',
      leaveOut: ['jump-scares'],
    })
  })

  it('does not keep an age for kids who are no longer watching', async () => {
    renderPage()
    await ready()

    await userEvent.click(button('With kids'))
    await userEvent.click(
      screen.getByRole('combobox', { name: 'Youngest viewer' }),
    )
    await userEvent.click(await screen.findByRole('option', { name: '7 to 9' }))
    await userEvent.click(button('With kids'))
    await userEvent.click(button('Continue'))

    await screen.findByText('Taste page')
    expect(readFilters()).toMatchObject({ viewers: [], youngestViewer: '' })
  })

  it('goes back to the defaults when skipping', async () => {
    useFiltersStore.setState({
      ...DEFAULT_FILTERS,
      kind: 'movie',
      leaveOut: ['drug-use'],
    })
    renderPage()
    await ready()
    expect(radio('Movies')).toHaveAttribute('aria-checked', 'true')

    await userEvent.click(button('Skip and use defaults'))

    await screen.findByText('Taste page')
    expect(readFilters()).toEqual(DEFAULT_FILTERS)
    expect(saveRequests).toEqual([])
  })

  it('starts from the answers kept earlier in the session', async () => {
    useFiltersStore.setState({
      ...DEFAULT_FILTERS,
      touched: true,
      minRating: '8',
      leaveOut: ['drug-use'],
    })
    saved = { minRating: 6, minVotes: 1000, leaveOut: ['jump-scares'] }
    renderPage()
    await ready()

    // This session's answers win over what the account has saved.
    expect(radio('8.0+')).toHaveAttribute('aria-checked', 'true')
    expect(button('Drug use')).toHaveAttribute('aria-pressed', 'true')
    expect(button('Jump scares')).toHaveAttribute('aria-pressed', 'false')
    expect(screen.getByText('1 left out')).toBeInTheDocument()
  })

  it('starts from the saved defaults when this session has no answers', async () => {
    saved = {
      minRating: 7,
      minVotes: 10000,
      leaveOut: ['sexual-violence', 'drug-use'],
    }
    renderPage()
    await ready()

    expect(radio('7.0+')).toHaveAttribute('aria-checked', 'true')
    expect(radio('10K+')).toHaveAttribute('aria-checked', 'true')
    expect(button('Sexual violence')).toHaveAttribute('aria-pressed', 'true')
    expect(button('Drug use')).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByText('2 left out')).toBeInTheDocument()
    // What describes this evening is never taken from the account.
    expect(radio('Either')).toHaveAttribute('aria-checked', 'true')
    expect(button('With kids')).toHaveAttribute('aria-pressed', 'false')
  })

  it('treats a saved limit the filters no longer offer as no limit', async () => {
    saved = { minRating: 9, minVotes: null, leaveOut: [] }
    renderPage()
    await ready()

    for (const name of ['6.0+', '7.0+', '8.0+'])
      expect(radio(name)).toHaveAttribute('aria-checked', 'false')
  })

  it('saves only what describes the person, and sends no limit as null', async () => {
    renderPage()
    await ready()

    await userEvent.click(radio('TV shows'))
    await userEvent.click(button('With a partner'))
    await userEvent.click(radio('10+ eps'))
    await userEvent.click(button('Drug use'))
    await userEvent.click(button('Continue'))

    await screen.findByText('Taste page')
    expect(saveRequests).toEqual([
      { minRating: null, minVotes: null, leaveOut: ['drug-use'] },
    ])
  })

  it('saves clearing everything, so a removed default stays removed', async () => {
    saved = { minRating: 8, minVotes: 1000, leaveOut: ['drug-use'] }
    renderPage()
    await ready()

    await userEvent.click(button('Drug use'))
    // "Any" appears once per quality group; the first is the rating.
    await userEvent.click(screen.getAllByRole('radio', { name: 'Any' })[0])
    await userEvent.click(button('Continue'))

    await screen.findByText('Taste page')
    expect(saveRequests[0]).toMatchObject({ minRating: null, leaveOut: [] })
  })

  it('stays on the page, keeps the answers and offers a retry when saving fails', async () => {
    saveStatus = 500
    renderPage()
    await ready()

    await userEvent.click(button('Drug use'))
    await userEvent.click(button('Continue'))

    expect(
      await screen.findByText(
        "We couldn't save your filters. Check your connection and try again.",
      ),
    ).toBeInTheDocument()
    expect(screen.queryByText('Taste page')).not.toBeInTheDocument()
    expect(button('Drug use')).toHaveAttribute('aria-pressed', 'true')

    saveStatus = 200
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    await screen.findByText('Taste page')
    expect(saveRequests).toHaveLength(2)
  })

  it('offers a retry when the saved defaults fail to load', async () => {
    savedStatus = 500
    renderPage()
    expect(
      await screen.findByText("We couldn't load the filter choices."),
    ).toBeInTheDocument()

    savedStatus = 200
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    await ready()
  })

  it('links back to step 2', async () => {
    renderPage()
    await ready()
    await userEvent.click(screen.getByRole('link', { name: 'Back' }))
    await screen.findByText('Where you watch page')
  })

  it('offers a retry when the choices fail to load', async () => {
    optionsStatus = 500
    renderPage()
    expect(
      await screen.findByText("We couldn't load the filter choices."),
    ).toBeInTheDocument()

    optionsStatus = 200
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    await ready()
  })
})
