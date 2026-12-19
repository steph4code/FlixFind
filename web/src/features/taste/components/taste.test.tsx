import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { FavoritesPanel } from './favorites-panel'
import { RatingGrid } from './rating-grid'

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

type Title = {
  titleId: number
  kind: 'tv' | 'movie'
  name: string
  year: number | null
  originCountry: string
  posterPath: string | null
}
type Saved = {
  titleId: number
  rating: string | null
  didNotFinish: boolean
  isFavorite: boolean
}

const bear: Title = {
  titleId: 1,
  kind: 'tv',
  name: 'The Bear',
  year: 2022,
  originCountry: 'US',
  posterPath: null,
}
const bureau: Title = {
  titleId: 2,
  kind: 'tv',
  name: 'The Bureau',
  year: 2015,
  originCountry: 'FR',
  posterPath: null,
}
const dark: Title = {
  titleId: 3,
  kind: 'tv',
  name: 'Dark',
  year: 2017,
  originCountry: 'DE',
  posterPath: '/dark.jpg',
}
const catalog = [bear, bureau, dark]

let saved: Saved[]
let requests: { method: string; path: string; body?: unknown }[]
let lookups: string[]

function respond(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' },
  })
}

beforeEach(() => {
  saved = []
  requests = []
  lookups = []
  network.handler = async (request) => {
    const url = new URL(request.url)
    if (request.method === 'GET') {
      if (url.pathname.endsWith('/titles/lookup')) {
        const q = url.searchParams.get('q') ?? ''
        lookups.push(q)
        return respond(
          catalog.filter((t) => t.name.toLowerCase().includes(q.toLowerCase())),
        )
      }
      if (url.pathname.endsWith('/titles/taste-suggestions')) {
        return respond([dark])
      }
      if (url.pathname.endsWith('/account/favorites')) {
        return respond(
          saved
            .filter((r) => r.isFavorite)
            .map((r) => catalog.find((t) => t.titleId === r.titleId)),
        )
      }
      return respond({ reactions: saved })
    }
    const body = request.method === 'PUT' ? await request.json() : undefined
    requests.push({ method: request.method, path: url.pathname, body })
    const titleId = Number(/\/reactions\/(\d+)$/.exec(url.pathname)?.[1])
    saved = saved.filter((r) => r.titleId !== titleId)
    if (request.method === 'PUT') {
      saved.push({ titleId, ...body })
      return respond({ titleId, ...body })
    }
    return new Response(null, { status: 204 })
  }
})

function renderWithClient(ui: React.ReactElement) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  })
  return render(<QueryClientProvider client={client}>{ui}</QueryClientProvider>)
}

const liked = (titleId: number, isFavorite = true): Saved => ({
  titleId,
  rating: 'liked',
  didNotFinish: false,
  isFavorite,
})

describe('FavoritesPanel', () => {
  it('shows the saved favorites as chips and offers a search for one more', async () => {
    saved = [liked(1)]
    renderWithClient(<FavoritesPanel />)

    const list = await screen.findByRole('list', { name: 'Your favorites' })
    expect(within(list).getByText('The Bear')).toBeInTheDocument()
    expect(
      screen.getByRole('combobox', { name: 'Search for one more' }),
    ).toBeInTheDocument()
    expect(screen.getByLabelText('Search for one more')).toBeInTheDocument()
  })

  it('looks titles up as the person types, and adds the one they pick as a liked favorite', async () => {
    const user = userEvent.setup()
    renderWithClient(<FavoritesPanel />)

    await user.type(
      await screen.findByRole('combobox', { name: 'Search for a favorite' }),
      'the b',
    )
    const option = await screen.findByRole('option', { name: /The Bureau/ })
    expect(option).toHaveTextContent('Series · France · 2015')
    await user.click(option)

    await waitFor(() =>
      expect(requests).toContainEqual({
        method: 'PUT',
        path: '/api/account/reactions/2',
        body: { rating: 'liked', didNotFinish: false, isFavorite: true },
      }),
    )
    expect(
      await within(
        await screen.findByRole('list', { name: 'Your favorites' }),
      ).findByText('The Bureau'),
    ).toBeInTheDocument()
    expect(screen.getByRole('combobox')).toHaveValue('')
  })

  it('does not ask for a name of one character', async () => {
    const user = userEvent.setup()
    renderWithClient(<FavoritesPanel />)

    await user.type(await screen.findByRole('combobox'), 't')
    await new Promise((resolve) => setTimeout(resolve, 400))

    expect(lookups).toEqual([])
  })

  it('does not offer a title that is already a favorite', async () => {
    const user = userEvent.setup()
    saved = [liked(1)]
    renderWithClient(<FavoritesPanel />)
    await screen.findByRole('list', { name: 'Your favorites' })

    await user.type(screen.getByRole('combobox'), 'the b')

    await screen.findByRole('option', { name: /The Bureau/ })
    expect(
      screen.queryByRole('option', { name: /The Bear/ }),
    ).not.toBeInTheDocument()
  })

  it('says so when nothing matches', async () => {
    const user = userEvent.setup()
    renderWithClient(<FavoritesPanel />)

    await user.type(await screen.findByRole('combobox'), 'zzz')

    expect(
      await screen.findByText(/We couldn't find “zzz”/),
    ).toBeInTheDocument()
  })

  it('says nothing about matches until there are two characters', async () => {
    const user = userEvent.setup()
    renderWithClient(<FavoritesPanel />)

    await user.type(await screen.findByRole('combobox'), 'z')

    expect(screen.queryByText(/We couldn't find/)).not.toBeInTheDocument()
  })

  it('stops offering the search at three, and takes a favorite off with its remove button (the title stays liked)', async () => {
    const user = userEvent.setup()
    saved = [liked(1), liked(2), liked(3)]
    renderWithClient(<FavoritesPanel />)

    expect(
      await screen.findByText("That's your three. Remove one to add another."),
    ).toBeInTheDocument()
    expect(screen.queryByRole('combobox')).not.toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Remove Dark' }))

    await waitFor(() =>
      expect(requests).toContainEqual({
        method: 'PUT',
        path: '/api/account/reactions/3',
        body: { rating: 'liked', didNotFinish: false, isFavorite: false },
      }),
    )
    expect(await screen.findByRole('combobox')).toBeInTheDocument()
  })
})

describe('RatingGrid', () => {
  it('lists each suggested title with its details and rating controls', async () => {
    renderWithClient(<RatingGrid />)

    expect(
      await screen.findByRole('heading', { name: 'Dark', level: 3 }),
    ).toBeInTheDocument()
    expect(screen.getByText('Series · Germany · 2017')).toBeInTheDocument()
    expect(
      screen.getByRole('radiogroup', { name: 'What did you think of Dark?' }),
    ).toBeInTheDocument()
  })

  it('saves a rating for the title', async () => {
    const user = userEvent.setup()
    renderWithClient(<RatingGrid />)
    await screen.findByRole('heading', { name: 'Dark' })
    await waitFor(() =>
      expect(screen.getByRole('radio', { name: 'Liked it' })).toBeEnabled(),
    )

    await user.click(screen.getByRole('radio', { name: 'Not for me' }))

    await waitFor(() =>
      expect(requests).toContainEqual({
        method: 'PUT',
        path: '/api/account/reactions/3',
        body: { rating: 'disliked', didNotFinish: false, isFavorite: false },
      }),
    )
  })

  it('offers a retry when the titles do not load', async () => {
    network.handler = async () => respond({ title: 'Boom' }, 500)
    renderWithClient(<RatingGrid />)

    expect(await screen.findByRole('alert')).toHaveTextContent(
      "We couldn't load the titles.",
    )
    expect(
      screen.getByRole('button', { name: 'Try again' }),
    ).toBeInTheDocument()
  })
})
