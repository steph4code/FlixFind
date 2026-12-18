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
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { useOnboardingStore, useWhereStore } from '../../onboarding'
import { useSaveStatusStore } from '../store'
import { SettingsPage } from './settings-page'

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

const auth = vi.hoisted(() => ({
  user: {
    email: 'maya@example.com',
    signInMethod: 'password',
  } as { email: string; signInMethod: 'password' | 'google' },
  calls: [] as string[],
  signOut: vi.fn(),
  updatePassword: vi.fn(),
  deleteUser: vi.fn(),
  amplifySignOut: vi.fn(),
}))
vi.mock('@/lib/auth/use-current-user', () => ({
  useCurrentUser: () => ({ data: auth.user }),
  useSignOut: () => ({ mutate: auth.signOut, isPending: false }),
}))
vi.mock('aws-amplify/auth', () => ({
  updatePassword: auth.updatePassword,
  deleteUser: auth.deleteUser,
  signOut: auth.amplifySignOut,
}))

const service = (serviceId: number, name: string) => ({
  serviceId,
  slug: name.toLowerCase().replace(/\W+/g, '-'),
  name,
  accessModel: 'subscription',
  logoPath: null,
})

// 12 for the grid, then 2 that only "Show all" reveals.
const US_SERVICES = [
  ...Array.from({ length: 12 }, (_, i) => service(i + 1, `Stream ${i + 1}`)),
  service(13, 'The Criterion Channel'),
  service(14, 'Mubi'),
]
const GB_SERVICES = [US_SERVICES[0], US_SERVICES[1], service(101, 'Britbox')]

type Recommendation = {
  subtitles: 'any' | 'english'
  includeSeen: boolean
  includeWatchlist: boolean
  includeSurprises: boolean
}

type Api = {
  account: { homeCountry: string | null }
  mine: number[]
  filters: {
    minRating: number | null
    minVotes: number | null
    leaveOut: string[]
  }
  recommendation: Recommendation
  /** Status the next PUTs answer with. */
  putStatus: number
}

let api: Api
let serviceSaves: { homeCountry: string; serviceIds: number[] }[]
let filterSaves: Api['filters'][]
let recommendationSaves: Recommendation[]
/** Milliseconds the next recommendation save takes, so two saves can overlap. */
let saveDelay: number
let deleteStatus: number

const respond = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' },
  })

async function handle(request: Request) {
  const { pathname, searchParams } = new URL(request.url)
  const put = request.method === 'PUT'
  switch (pathname) {
    case '/api/countries':
      return respond([
        { code: 'GB', name: 'United Kingdom' },
        { code: 'US', name: 'United States' },
      ])
    case '/api/streaming-services':
      return respond(
        searchParams.get('country') === 'GB' ? GB_SERVICES : US_SERVICES,
      )
    case '/api/account':
      if (request.method === 'DELETE') {
        auth.calls.push('api')
        return deleteStatus === 204
          ? new Response(null, { status: 204 })
          : respond({}, deleteStatus)
      }
      return respond({ subtitles: 'any', hasPreferences: true, ...api.account })
    case '/api/filter-options':
      return respond({
        ageBands: [],
        minRatings: [5, 6, 7, 8, 9],
        minVotes: [1000, 10000, 100000],
        minEpisodes: [],
        contentWarnings: [
          { slug: 'sexual-violence', label: 'Sexual violence' },
          { slug: 'harm-to-animals', label: 'Harm to animals' },
        ],
      })
    case '/api/account/services': {
      if (!put) return respond({ serviceIds: api.mine })
      const body = await request.json()
      if (api.putStatus !== 200) return respond({}, api.putStatus)
      serviceSaves.push(body)
      return respond({ serviceIds: body.serviceIds })
    }
    case '/api/account/filters': {
      if (!put) return respond(api.filters)
      const body = await request.json()
      if (api.putStatus !== 200) return respond({}, api.putStatus)
      filterSaves.push(body)
      api.filters = body
      return respond(body)
    }
    case '/api/account/recommendation-settings': {
      if (!put) return respond(api.recommendation)
      const body = await request.json()
      if (api.putStatus !== 200) return respond({}, api.putStatus)
      if (saveDelay) await new Promise((r) => setTimeout(r, saveDelay))
      recommendationSaves.push(body)
      api.recommendation = body
      return respond(body)
    }
  }
  return respond({}, 404)
}

function renderPage() {
  const root = createRootRoute()
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({
        getParentRoute: () => root,
        path: '/settings',
        component: SettingsPage,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/',
        component: () => <p>Home</p>,
      }),
    ]),
    history: createMemoryHistory({ initialEntries: ['/settings'] }),
  })
  const client = new QueryClient({
    defaultOptions: {
      queries: { retry: false },
      mutations: { retry: false },
    },
  })
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
  return { router, client }
}

// A tile's name is its label followed directly by its subtitle ("Stream 1Subscription").
const tile = (name: string) =>
  screen.findByRole('button', { name: new RegExp(`^${name}Subscription`) })

beforeEach(() => {
  sessionStorage.clear()
  useWhereStore.getState().clearWhere()
  useSaveStatusStore.setState({ sections: {}, counter: 0 })
  serviceSaves = []
  filterSaves = []
  recommendationSaves = []
  saveDelay = 0
  deleteStatus = 204
  auth.user = { email: 'maya@example.com', signInMethod: 'password' }
  auth.calls = []
  auth.signOut.mockReset()
  auth.updatePassword.mockReset().mockResolvedValue(undefined)
  auth.deleteUser.mockReset().mockImplementation(async () => {
    auth.calls.push('deleteUser')
  })
  auth.amplifySignOut.mockReset().mockResolvedValue(undefined)
  api = {
    account: { homeCountry: 'US' },
    mine: [1, 2],
    filters: { minRating: 7, minVotes: 10000, leaveOut: ['sexual-violence'] },
    recommendation: {
      subtitles: 'any',
      includeSeen: true,
      includeWatchlist: false,
      includeSurprises: true,
    },
    putStatus: 200,
  }
  network.handler = handle
})

describe('SettingsPage', () => {
  it('has a heading, a nav to each section and a card for each', async () => {
    renderPage()
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Settings' }),
    ).toBeInTheDocument()
    const nav = screen.getByRole('navigation', { name: 'On this page' })
    expect(
      within(nav)
        .getAllByRole('link')
        .map((a) => [a.textContent, a.getAttribute('href')]),
    ).toEqual([
      ['Where you watch', '#where'],
      ['Language', '#language'],
      ['Ratings', '#ratings'],
      ['Content warnings', '#warnings'],
      ['Recommendations', '#recommendations'],
      ['Account', '#account'],
    ])
    expect(
      screen.getAllByRole('heading', { level: 2 }).map((h) => h.textContent),
    ).toEqual([
      'Where you watch',
      'Language',
      'Ratings',
      'Content warnings',
      'Recommendations',
      'Account',
    ])
  })

  it('loads each section with the saved values and saves nothing', async () => {
    renderPage()
    expect(
      await screen.findByRole('combobox', { name: 'Country' }),
    ).toHaveTextContent('United States')
    expect(await tile('Stream 1')).toHaveAttribute('aria-pressed', 'true')
    expect(await tile('Stream 2')).toHaveAttribute('aria-pressed', 'true')
    expect(await tile('Stream 3')).toHaveAttribute('aria-pressed', 'false')
    expect(
      await screen.findByRole('radio', { name: 'Subtitles are fine' }),
    ).toBeChecked()
    expect(await screen.findByRole('slider')).toHaveAttribute(
      'aria-valuetext',
      '7 and up',
    )
    expect(
      screen.getByRole('combobox', { name: 'Minimum number of IMDb ratings' }),
    ).toHaveTextContent('10K+')
    expect(
      await screen.findByRole('button', { name: 'Sexual violence' }),
    ).toHaveAttribute('aria-pressed', 'true')
    expect(
      screen.getByRole('button', { name: 'Harm to animals' }),
    ).toHaveAttribute('aria-pressed', 'false')
    expect(
      screen.getByText('Streaming data from JustWatch'),
    ).toBeInTheDocument()
    expect(
      screen.getByText('Changes save automatically').closest('[role="status"]'),
    ).toBeInTheDocument()
    expect([serviceSaves, filterSaves, recommendationSaves]).toEqual([
      [],
      [],
      [],
    ])
  })

  it('saves the language with the other three settings unchanged', async () => {
    renderPage()
    await userEvent.click(
      await screen.findByRole('radio', { name: 'English-language only' }),
    )
    await waitFor(() => expect(recommendationSaves).toHaveLength(1))
    expect(recommendationSaves[0]).toEqual({
      subtitles: 'english',
      includeSeen: true,
      includeWatchlist: false,
      includeSurprises: true,
    })
    expect(await screen.findByText('Saved')).toBeInTheDocument()
  })

  it('saves a warning with the rating and votes unchanged', async () => {
    renderPage()
    await userEvent.click(
      await screen.findByRole('button', { name: 'Harm to animals' }),
    )
    await waitFor(() => expect(filterSaves).toHaveLength(1))
    expect(filterSaves[0]).toEqual({
      minRating: 7,
      minVotes: 10000,
      leaveOut: ['sexual-violence', 'harm-to-animals'],
    })
  })

  it('saves the votes at once with the rating and warnings unchanged', async () => {
    renderPage()
    await userEvent.click(
      await screen.findByRole('combobox', {
        name: 'Minimum number of IMDb ratings',
      }),
    )
    await userEvent.click(await screen.findByRole('option', { name: '100K+' }))
    await waitFor(() => expect(filterSaves).toHaveLength(1))
    expect(filterSaves[0]).toEqual({
      minRating: 7,
      minVotes: 100000,
      leaveOut: ['sexual-violence'],
    })
  })

  it('saves a slider drag once, after the person stops', async () => {
    renderPage()
    const slider = await screen.findByRole('slider')
    slider.focus()
    await userEvent.keyboard('{ArrowRight}{ArrowRight}')
    expect(slider).toHaveAttribute('aria-valuetext', '9 and up')
    // Nothing is sent while they are still moving it.
    expect(filterSaves).toHaveLength(0)
    await waitFor(() => expect(filterSaves).toHaveLength(1), { timeout: 3000 })
    expect(filterSaves[0]).toEqual({
      minRating: 9,
      minVotes: 10000,
      leaveOut: ['sexual-violence'],
    })
    await new Promise((resolve) => setTimeout(resolve, 800))
    expect(filterSaves).toHaveLength(1)
  })

  it('keeps the value, shows the error and saves again on "Try again"', async () => {
    api.putStatus = 500
    renderPage()
    const warning = await screen.findByRole('button', {
      name: 'Harm to animals',
    })
    await userEvent.click(warning)
    expect(
      await screen.findAllByText("Couldn't save your changes"),
    ).not.toHaveLength(0)
    // The person's choice is still on screen.
    expect(warning).toHaveAttribute('aria-pressed', 'true')
    expect(filterSaves).toHaveLength(0)

    api.putStatus = 200
    await userEvent.click(
      screen.getAllByRole('button', { name: 'Try again' })[0],
    )
    await waitFor(() => expect(filterSaves).toHaveLength(1))
    expect(filterSaves[0].leaveOut).toEqual([
      'sexual-violence',
      'harm-to-animals',
    ])
    await waitFor(() =>
      expect(screen.queryByText("Couldn't save your changes")).toBeNull(),
    )
    expect(await screen.findByText('Saved')).toBeInTheDocument()
  })

  it('saves a service with the country in one request', async () => {
    renderPage()
    await userEvent.click(await tile('Stream 3'))
    await waitFor(() => expect(serviceSaves).toHaveLength(1))
    expect(serviceSaves[0]).toEqual({
      homeCountry: 'US',
      serviceIds: [1, 2, 3],
    })
    expect(useWhereStore.getState().homeCountry).toBe('US')
  })

  it('drops services the new country does not offer and saves them with the country', async () => {
    api.mine = [1, 2, 13]
    renderPage()
    await userEvent.click(
      await screen.findByRole('combobox', { name: 'Country' }),
    )
    await userEvent.click(
      await screen.findByRole('option', { name: 'United Kingdom' }),
    )
    await waitFor(() => expect(serviceSaves).toHaveLength(1))
    expect(serviceSaves[0]).toEqual({ homeCountry: 'GB', serviceIds: [1, 2] })
    expect(useWhereStore.getState().homeCountry).toBe('GB')
    expect(
      await screen.findByRole('button', { name: /^BritboxSubscription/ }),
    ).toBeInTheDocument()
  })

  it('reveals the other services with "Show all" and saves one picked there', async () => {
    renderPage()
    const showAll = await screen.findByRole('button', {
      name: 'Show all 14 services',
    })
    expect(showAll).toHaveAttribute('aria-expanded', 'false')
    await userEvent.click(showAll)
    expect(
      screen.getByRole('button', { name: 'Show fewer services' }),
    ).toHaveAttribute('aria-expanded', 'true')
    await userEvent.type(screen.getByRole('searchbox'), 'mubi')
    await userEvent.click(await tile('Mubi'))
    await waitFor(() => expect(serviceSaves).toHaveLength(1))
    expect(serviceSaves[0].serviceIds).toEqual([1, 2, 14])
  })

  it('shows an error with a retry in a card that fails to load, leaving the others alone', async () => {
    const base = network.handler
    network.handler = async (request) =>
      new URL(request.url).pathname === '/api/account/recommendation-settings'
        ? respond({}, 500)
        : base(request)
    renderPage()
    const language = (
      await screen.findByRole('heading', { name: 'Language' })
    ).closest('section')!
    expect(
      await within(language).findByText("We couldn't load this section."),
    ).toBeInTheDocument()
    expect(
      within(language).getByRole('button', { name: 'Try again' }),
    ).toBeInTheDocument()
    expect(await tile('Stream 1')).toBeInTheDocument()
  })
})

const seen = () =>
  screen.findByRole('switch', { name: "Include titles I've already seen" })
const onWatchlist = () =>
  screen.findByRole('switch', { name: 'Include titles on my watchlist' })
const surprises = () =>
  screen.findByRole('switch', { name: 'Mix in a few surprises' })

describe('Recommendations section', () => {
  it('shows each switch as saved, with its helper text', async () => {
    renderPage()
    expect(await seen()).toBeChecked()
    expect(await seen()).toHaveAccessibleDescription(
      "Anything you've rated or liked",
    )
    expect(await onWatchlist()).not.toBeChecked()
    expect(await surprises()).toBeChecked()
    expect(recommendationSaves).toEqual([])
  })

  it('saves a switch with the subtitles and the other switches unchanged', async () => {
    renderPage()
    await userEvent.click(await onWatchlist())
    await waitFor(() => expect(recommendationSaves).toHaveLength(1))
    expect(recommendationSaves[0]).toEqual({
      subtitles: 'any',
      includeSeen: true,
      includeWatchlist: true,
      includeSurprises: true,
    })
    expect(await screen.findByText('Saved')).toBeInTheDocument()
  })

  it('keeps both a switch and the subtitles when they change in quick succession', async () => {
    saveDelay = 50
    renderPage()
    await userEvent.click(await surprises())
    await userEvent.click(
      await screen.findByRole('radio', { name: 'English-language only' }),
    )
    await waitFor(() => expect(recommendationSaves).toHaveLength(2))
    // The second save ran after the first finished, so it carries the first one's change too.
    expect(recommendationSaves[1]).toEqual({
      subtitles: 'english',
      includeSeen: true,
      includeWatchlist: false,
      includeSurprises: false,
    })
    expect(api.recommendation).toEqual(recommendationSaves[1])
  })

  it('shows the error and saves again on "Try again"', async () => {
    api.putStatus = 500
    renderPage()
    const toggle = await seen()
    await userEvent.click(toggle)
    expect(
      await screen.findAllByText("Couldn't save your changes"),
    ).not.toHaveLength(0)
    expect(toggle).not.toBeChecked()
    api.putStatus = 200
    await userEvent.click(
      screen.getAllByRole('button', { name: 'Try again' })[0],
    )
    await waitFor(() => expect(recommendationSaves).toHaveLength(1))
    expect(recommendationSaves[0].includeSeen).toBe(false)
  })
})

describe('Account section', () => {
  const account = async () =>
    within(
      (await screen.findByRole('heading', { name: 'Account' })).closest(
        'section',
      )!,
    )

  it('shows the email read-only', async () => {
    renderPage()
    const email = (await account()).getByLabelText('Email')
    expect(email).toHaveValue('maya@example.com')
    expect(email).toHaveAttribute('readonly')
  })

  it('offers Change password to people who sign in with a password', async () => {
    renderPage()
    expect(
      (await account()).getByRole('button', { name: 'Change password' }),
    ).toBeInTheDocument()
  })

  it('tells Google users there is no password to change', async () => {
    auth.user = { email: 'maya@example.com', signInMethod: 'google' }
    renderPage()
    const section = await account()
    expect(
      section.queryByRole('button', { name: 'Change password' }),
    ).toBeNull()
    expect(
      section.getByText(
        'You sign in with Google, so there is no password to change.',
      ),
    ).toBeInTheDocument()
  })

  it('signs out and goes home', async () => {
    const { router } = renderPage()
    await userEvent.click(
      (await account()).getByRole('button', { name: 'Sign out' }),
    )
    expect(auth.signOut).toHaveBeenCalledTimes(1)
    auth.signOut.mock.calls[0][1].onSuccess()
    await waitFor(() => expect(router.state.location.pathname).toBe('/'))
  })
})

describe('Change password dialog', () => {
  async function openDialog() {
    renderPage()
    const trigger = await screen.findByRole('button', {
      name: 'Change password',
    })
    await userEvent.click(trigger)
    const dialog = await screen.findByRole('dialog', {
      name: 'Change password',
    })
    return { trigger, dialog }
  }
  const fill = async (current: string, next: string, confirm = next) => {
    await userEvent.type(screen.getByLabelText('Current password'), current)
    await userEvent.type(screen.getByLabelText('New password'), next)
    await userEvent.type(screen.getByLabelText('Confirm new password'), confirm)
    await userEvent.click(screen.getByRole('button', { name: 'Save password' }))
  }
  const cognitoError = (name: string) =>
    Object.assign(new Error('raw AWS text'), { name })

  it('explains each mistake, linked to its field', async () => {
    await openDialog()
    await fill('old-password', 'short', 'other')
    const newField = screen.getByLabelText('New password')
    expect(newField).toHaveAttribute('aria-invalid', 'true')
    expect(newField).toHaveAccessibleDescription(/Use at least 8 characters/)
    expect(
      screen.getByRole('link', { name: 'Use at least 8 characters.' }),
    ).toBeInTheDocument()
    expect(auth.updatePassword).not.toHaveBeenCalled()
  })

  it('needs a new password that differs from the current one and matches its confirmation', async () => {
    await openDialog()
    await fill('same-password', 'same-password')
    expect(
      await screen.findAllByText(
        "Choose a password that's different from your current one.",
      ),
    ).not.toHaveLength(0)
    await userEvent.clear(screen.getByLabelText('New password'))
    await userEvent.type(screen.getByLabelText('New password'), 'brand-new-one')
    await userEvent.click(screen.getByRole('button', { name: 'Save password' }))
    expect(
      await screen.findAllByText("The two new passwords don't match."),
    ).not.toHaveLength(0)
    expect(auth.updatePassword).not.toHaveBeenCalled()
  })

  it('changes the password, closes, says so and returns focus to the button', async () => {
    const { trigger } = await openDialog()
    await fill('old-password', 'brand-new-one')
    await waitFor(() =>
      expect(auth.updatePassword).toHaveBeenCalledWith({
        oldPassword: 'old-password',
        newPassword: 'brand-new-one',
      }),
    )
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull())
    expect(screen.getByText('Password changed')).toBeInTheDocument()
    expect(screen.getByText('Password changed')).toHaveAttribute(
      'role',
      'status',
    )
    expect(trigger).toHaveFocus()
  })

  it.each([
    [
      'NotAuthorizedException',
      "That isn't your current password.",
      'Current password',
    ],
    [
      'InvalidPasswordException',
      "That password isn't strong enough. Use at least 8 characters.",
      'New password',
    ],
  ])(
    'shows %s on its field and keeps the dialog open',
    async (name, text, label) => {
      auth.updatePassword.mockRejectedValue(cognitoError(name))
      await openDialog()
      await fill('old-password', 'brand-new-one')
      expect((await screen.findAllByText(text)).length).toBeGreaterThan(0)
      expect(screen.getByLabelText(label)).toHaveAttribute(
        'aria-invalid',
        'true',
      )
      expect(screen.getByLabelText(label)).toHaveAccessibleDescription(
        expect.stringContaining(text),
      )
      expect(screen.getByRole('dialog')).toBeInTheDocument()
    },
  )

  it('announces too many attempts', async () => {
    auth.updatePassword.mockRejectedValue(
      cognitoError('LimitExceededException'),
    )
    await openDialog()
    await fill('old-password', 'brand-new-one')
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Too many tries. Wait a few minutes and try again.',
    )
  })
})

describe('Delete account dialog', () => {
  async function openDialog() {
    const rendered = renderPage()
    const trigger = await screen.findByRole('button', {
      name: 'Delete account',
    })
    await userEvent.click(trigger)
    const dialog = await screen.findByRole('dialog', {
      name: 'Delete your account?',
    })
    return { ...rendered, trigger, dialog }
  }

  it('explains what is lost and puts focus on Cancel', async () => {
    const { dialog } = await openDialog()
    expect(dialog).toHaveAccessibleDescription(
      /taste ratings, watchlist, streaming services and settings.*can't undo it.*sign up again/,
    )
    expect(within(dialog).getByRole('button', { name: 'Cancel' })).toHaveFocus()
  })

  it('cancels with Esc and returns focus to the button', async () => {
    const { trigger } = await openDialog()
    await userEvent.keyboard('{Escape}')
    expect(screen.queryByRole('dialog')).toBeNull()
    expect(trigger).toHaveFocus()
    expect(auth.calls).toEqual([])
  })

  it('deletes the data, then the sign-in, then clears this browser and goes home', async () => {
    useOnboardingStore.getState().setDraft({ notes: 'something' })
    useWhereStore.getState().setWhere({ homeCountry: 'US' })
    const { router, client, dialog } = await openDialog()
    expect(client.getQueryCache().getAll().length).toBeGreaterThan(0)
    await userEvent.click(
      within(dialog).getByRole('button', { name: 'Delete account' }),
    )
    await waitFor(() => expect(router.state.location.pathname).toBe('/'))
    await waitFor(() => expect(client.getQueryCache().getAll()).toHaveLength(0))
    expect(auth.calls).toEqual(['api', 'deleteUser'])
    expect(useOnboardingStore.getState().draft.notes).toBe('')
    expect(useWhereStore.getState().homeCountry).toBeNull()
  })

  it('stops and offers a retry when the data could not be deleted', async () => {
    deleteStatus = 500
    const { router, dialog } = await openDialog()
    await userEvent.click(
      within(dialog).getByRole('button', { name: 'Delete account' }),
    )
    expect(await screen.findByRole('alert')).toHaveTextContent(
      "We couldn't delete your account",
    )
    expect(auth.deleteUser).not.toHaveBeenCalled()
    expect(router.state.location.pathname).toBe('/settings')
    deleteStatus = 204
    await userEvent.click(
      within(dialog).getByRole('button', { name: 'Try again' }),
    )
    await waitFor(() => expect(router.state.location.pathname).toBe('/'))
    expect(auth.calls).toEqual(['api', 'api', 'deleteUser'])
  })

  it('still signs out, clears and goes home when only the sign-in deletion fails', async () => {
    auth.deleteUser.mockRejectedValue(new Error('no scope'))
    useWhereStore.getState().setWhere({ homeCountry: 'US' })
    const { router, dialog } = await openDialog()
    await userEvent.click(
      within(dialog).getByRole('button', { name: 'Delete account' }),
    )
    await waitFor(() => expect(router.state.location.pathname).toBe('/'))
    expect(auth.amplifySignOut).toHaveBeenCalled()
    expect(useWhereStore.getState().homeCountry).toBeNull()
    expect(screen.queryByRole('alert')).toBeNull()
  })

  it('disables both buttons while it runs', async () => {
    let finish!: () => void
    auth.deleteUser.mockImplementation(
      () => new Promise<void>((resolve) => (finish = resolve)),
    )
    const { dialog } = await openDialog()
    await userEvent.click(
      within(dialog).getByRole('button', { name: 'Delete account' }),
    )
    expect(
      await within(dialog).findByRole('button', { name: 'Deleting account…' }),
    ).toBeDisabled()
    expect(
      within(dialog).getByRole('button', { name: 'Cancel' }),
    ).toBeDisabled()
    await userEvent.keyboard('{Escape}')
    expect(screen.getByRole('dialog')).toBeInTheDocument()
    finish()
  })
})
