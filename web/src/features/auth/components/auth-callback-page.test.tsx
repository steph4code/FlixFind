import { render, screen } from '@testing-library/react'
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import { getCurrentUser } from 'aws-amplify/auth'
import { Hub } from 'aws-amplify/utils'
import { act } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { rememberReturnTo } from '@/lib/auth/redirect'
import { AuthCallbackPage } from './auth-callback-page'

vi.mock('aws-amplify/auth', () => ({ getCurrentUser: vi.fn() }))
vi.mock('aws-amplify/utils', () => ({ Hub: { listen: vi.fn() } }))

type HubListener = (data: { payload: { event: string } }) => void
let listener: HubListener

function renderCallback() {
  const root = createRootRoute()
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({
        getParentRoute: () => root,
        path: '/auth/callback',
        component: AuthCallbackPage,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/where-you-watch',
        component: () => <p>Where you watch page</p>,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/account',
        component: () => <p>Sign up page</p>,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/watchlist',
        component: () => <p>Watchlist page</p>,
      }),
    ]),
    history: createMemoryHistory({ initialEntries: ['/auth/callback'] }),
  })
  render(<RouterProvider router={router} />)
  return router
}

describe('AuthCallbackPage', () => {
  beforeEach(() => {
    vi.mocked(Hub.listen).mockImplementation(((
      _channel: string,
      cb: HubListener,
    ) => {
      listener = cb
      return () => {}
    }) as never)
    vi.mocked(getCurrentUser).mockRejectedValue(new Error('not signed in'))
  })

  afterEach(() => {
    rememberReturnTo()
    window.history.replaceState({}, '', '/')
    vi.clearAllMocks()
  })

  it('waits, then continues when Amplify finishes the sign-in', async () => {
    const router = renderCallback()
    expect(await screen.findByRole('status')).toHaveTextContent(
      'Signing you in…',
    )
    await act(async () => listener({ payload: { event: 'signedIn' } }))
    await screen.findByText('Where you watch page')
    expect(router.state.location.pathname).toBe('/onboarding/where-you-watch')
  })

  it('goes back to the page remembered by the sign-in page', async () => {
    rememberReturnTo('/watchlist')
    vi.mocked(getCurrentUser).mockResolvedValue({} as never)
    renderCallback()
    await screen.findByText('Watchlist page')
  })

  it('continues right away if the person is already signed in', async () => {
    vi.mocked(getCurrentUser).mockResolvedValue({} as never)
    renderCallback()
    await screen.findByText('Where you watch page')
  })

  it('shows an error when sign-in fails', async () => {
    renderCallback()
    await screen.findByRole('status')
    await act(async () =>
      listener({ payload: { event: 'signInWithRedirect_failure' } }),
    )
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Something went wrong or the sign-in was cancelled.',
    )
    expect(
      screen.getByRole('link', { name: 'Back to sign up' }),
    ).toBeInTheDocument()
  })

  it('shows an error when the provider sent one back', async () => {
    window.history.replaceState({}, '', '/auth/callback?error=access_denied')
    renderCallback()
    expect(await screen.findByRole('alert')).toBeInTheDocument()
    expect(Hub.listen).not.toHaveBeenCalled()
  })
})
