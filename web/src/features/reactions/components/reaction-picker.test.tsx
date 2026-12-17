import { useState } from 'react'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ReactionPicker } from './reaction-picker'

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

type Saved = {
  titleId: number
  rating: string | null
  didNotFinish: boolean
  isFavorite: boolean
}

let saved: Saved[]
let requests: { method: string; path: string; body?: unknown }[]
let failSave: boolean

function respond(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' },
  })
}

beforeEach(() => {
  saved = []
  requests = []
  failSave = false
  network.handler = async (request) => {
    const url = new URL(request.url)
    const body = request.method === 'PUT' ? await request.json() : undefined
    if (request.method !== 'GET') {
      requests.push({ method: request.method, path: url.pathname, body })
    }

    if (request.method === 'GET') {
      return url.pathname.endsWith('/favorites')
        ? respond([])
        : respond({ reactions: saved })
    }
    if (failSave) return respond({ title: 'Boom' }, 500)
    const titleId = Number(/\/reactions\/(\d+)$/.exec(url.pathname)?.[1])
    saved = saved.filter((r) => r.titleId !== titleId)
    if (request.method === 'PUT') {
      saved.push({ titleId, didNotFinish: false, isFavorite: false, ...body })
      return respond({ titleId, ...body })
    }
    return new Response(null, { status: 204 })
  }
})

function Harness({ titleId }: { titleId: number }) {
  const [notSeen, setNotSeen] = useState(false)
  return (
    <>
      <ReactionPicker
        titleId={titleId}
        titleName="Dark"
        notSeen={notSeen}
        onNotSeenChange={setNotSeen}
      />
      <output data-testid="not-seen">{String(notSeen)}</output>
    </>
  )
}

function renderPicker(titleId = 7) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  })
  return render(
    <QueryClientProvider client={client}>
      <Harness titleId={titleId} />
    </QueryClientProvider>,
  )
}

const GROUP = { name: 'What did you think of Dark?' }

async function ready() {
  await screen.findByRole('radiogroup', GROUP)
  await waitFor(() =>
    expect(screen.getByRole('radio', { name: 'Liked it' })).toBeEnabled(),
  )
}

describe('ReactionPicker', () => {
  it('offers three ratings in a group named after the title, plus the two other answers', async () => {
    renderPicker()
    await ready()

    for (const label of ['Liked it', 'It was okay', 'Not for me']) {
      expect(screen.getByRole('radio', { name: label })).toBeInTheDocument()
    }
    expect(
      screen.getByRole('checkbox', { name: "Didn't finish it" }),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: "Haven't seen it" }),
    ).toBeInTheDocument()
    expect(screen.getByText('How was what you saw?')).toBeInTheDocument()
  })

  it('shows a saved rating and did-not-finish together', async () => {
    saved = [
      { titleId: 7, rating: 'okay', didNotFinish: true, isFavorite: false },
    ]
    renderPicker()

    expect(
      await screen.findByRole('radio', { name: 'It was okay', checked: true }),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('checkbox', { name: "Didn't finish it" }),
    ).toBeChecked()
    expect(
      screen.getByText('It was okay', { selector: 'p' }),
    ).toBeInTheDocument()
  })

  it('ignores another title�s reaction', async () => {
    saved = [
      { titleId: 8, rating: 'liked', didNotFinish: false, isFavorite: false },
    ]
    renderPicker(7)
    await ready()

    expect(
      screen.queryByRole('radio', { checked: true }),
    ).not.toBeInTheDocument()
  })

  it('saves a rating, keeping what else was said', async () => {
    const user = userEvent.setup()
    saved = [
      { titleId: 7, rating: null, didNotFinish: true, isFavorite: false },
    ]
    renderPicker()
    await ready()

    await user.click(screen.getByRole('radio', { name: 'Liked it' }))

    expect(
      await screen.findByRole('radio', { name: 'Liked it', checked: true }),
    ).toBeInTheDocument()
    expect(requests).toContainEqual({
      method: 'PUT',
      path: '/api/account/reactions/7',
      body: { rating: 'liked', didNotFinish: true, isFavorite: false },
    })
  })

  it('saves did-not-finish on its own', async () => {
    const user = userEvent.setup()
    renderPicker()
    await ready()

    await user.click(screen.getByRole('checkbox', { name: "Didn't finish it" }))

    await waitFor(() =>
      expect(requests).toContainEqual({
        method: 'PUT',
        path: '/api/account/reactions/7',
        body: { rating: null, didNotFinish: true, isFavorite: false },
      }),
    )
    expect(
      screen.getByRole('checkbox', { name: "Didn't finish it" }),
    ).toBeChecked()
  })

  it('clears the reaction when the last thing said is taken back', async () => {
    const user = userEvent.setup()
    saved = [
      { titleId: 7, rating: 'liked', didNotFinish: false, isFavorite: false },
    ]
    renderPicker()
    await screen.findByRole('radio', { name: 'Liked it', checked: true })

    await user.click(screen.getByRole('radio', { name: 'Liked it' }))

    await waitFor(() =>
      expect(requests).toContainEqual({
        method: 'DELETE',
        path: '/api/account/reactions/7',
        body: undefined,
      }),
    )
    expect(
      screen.queryByRole('radio', { checked: true }),
    ).not.toBeInTheDocument()
  })

  it('gives up a favorite when the rating changes', async () => {
    const user = userEvent.setup()
    saved = [
      { titleId: 7, rating: 'liked', didNotFinish: false, isFavorite: true },
    ]
    renderPicker()
    await screen.findByRole('radio', { name: 'Liked it', checked: true })

    await user.click(screen.getByRole('radio', { name: 'It was okay' }))

    await waitFor(() =>
      expect(requests).toContainEqual({
        method: 'PUT',
        path: '/api/account/reactions/7',
        body: { rating: 'okay', didNotFinish: false, isFavorite: false },
      }),
    )
  })

  it("takes back earlier answers when 'Haven't seen it' is pressed, and saves nothing new", async () => {
    const user = userEvent.setup()
    saved = [
      { titleId: 7, rating: 'liked', didNotFinish: false, isFavorite: false },
    ]
    renderPicker()
    await screen.findByRole('radio', { name: 'Liked it', checked: true })

    await user.click(screen.getByRole('button', { name: "Haven't seen it" }))

    expect(screen.getByTestId('not-seen')).toHaveTextContent('true')
    await waitFor(() =>
      expect(requests.map((r) => r.method)).toEqual(['DELETE']),
    )
    expect(
      screen.queryByRole('radio', { checked: true }),
    ).not.toBeInTheDocument()
  })

  it("is no longer 'not seen' once the person answers", async () => {
    const user = userEvent.setup()
    renderPicker()
    await ready()
    await user.click(screen.getByRole('button', { name: "Haven't seen it" }))
    expect(screen.getByTestId('not-seen')).toHaveTextContent('true')

    await user.click(screen.getByRole('radio', { name: 'Liked it' }))

    expect(screen.getByTestId('not-seen')).toHaveTextContent('false')
  })

  it('says so, and goes back, when saving fails', async () => {
    const user = userEvent.setup()
    failSave = true
    renderPicker()
    await ready()

    await user.click(screen.getByRole('radio', { name: 'Liked it' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      "We couldn't save that. Try again.",
    )
    await waitFor(() =>
      expect(
        screen.queryByRole('radio', { checked: true }),
      ).not.toBeInTheDocument(),
    )
  })
})
