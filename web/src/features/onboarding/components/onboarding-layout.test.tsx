import { StrictMode } from 'react'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  Link,
  RouterProvider,
} from '@tanstack/react-router'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { DEFAULT_DRAFT, useOnboardingStore } from '../store'
import { OnboardingLayout } from './onboarding-layout'

const mocks = vi.hoisted(() => ({
  savePreferences: vi.fn(),
  getAccessToken: vi.fn(),
}))

// The generated client is mocked, not fetch. The generated TanStack helper still runs on top of it.
vi.mock('@/lib/api/generated/sdk.gen', async (importOriginal) => ({
  ...(await importOriginal<object>()),
  savePreferences: mocks.savePreferences,
}))
vi.mock('@/lib/auth/token', () => ({ getAccessToken: mocks.getAccessToken }))
vi.mock('aws-amplify/auth', () => ({}))

const DRAFT = {
  moods: ['cozy', 'dark'],
  subtitles: 'english' as const,
  notes: 'no gore',
}

function renderAt(path: string, { strict = false } = {}) {
  const root = createRootRoute()
  const onboarding = createRoute({
    getParentRoute: () => root,
    path: '/onboarding',
    component: OnboardingLayout,
  })
  const router = createRouter({
    routeTree: root.addChildren([
      // Where the Google callback and the email flow both start from.
      createRoute({
        getParentRoute: () => root,
        path: '/auth/callback',
        component: () => <Link to="/onboarding/where-you-watch">continue</Link>,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/account',
        component: () => <p>Sign up page</p>,
      }),
      onboarding.addChildren([
        createRoute({
          getParentRoute: () => onboarding,
          path: '/where-you-watch',
          component: () => (
            <>
              <p>Where you watch page</p>
              {/* This test-only route is not in the real route tree, so its type is cast. */}
              <Link to={'/onboarding/next' as '/onboarding'}>next</Link>
            </>
          ),
        }),
        createRoute({
          getParentRoute: () => onboarding,
          path: '/next',
          component: () => <p>Next step</p>,
        }),
      ]),
    ]),
    history: createMemoryHistory({ initialEntries: [path] }),
  })
  const tree = (
    <QueryClientProvider
      client={
        new QueryClient({ defaultOptions: { mutations: { retry: false } } })
      }
    >
      <RouterProvider router={router} />
    </QueryClientProvider>
  )
  render(strict ? <StrictMode>{tree}</StrictMode> : tree)
  return router
}

beforeEach(() => {
  mocks.savePreferences.mockReset()
  mocks.getAccessToken.mockReset()
  mocks.getAccessToken.mockResolvedValue('token')
  mocks.savePreferences.mockResolvedValue({ data: {} })
  sessionStorage.clear()
  useOnboardingStore.setState({ draft: DRAFT })
})

describe('OnboardingLayout', () => {
  it('saves the draft once and keeps it', async () => {
    renderAt('/onboarding/where-you-watch')

    expect(await screen.findByText('Where you watch page')).toBeInTheDocument()
    await waitFor(() => expect(mocks.savePreferences).toHaveBeenCalledTimes(1))
    expect(mocks.savePreferences.mock.calls[0][0]).toMatchObject({
      body: { subtitles: 'english' },
      throwOnError: true,
    })
    expect(useOnboardingStore.getState().draft).toEqual(DRAFT)
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('saves once after the Google callback step, and not again on later steps', async () => {
    const user = userEvent.setup()
    renderAt('/auth/callback')
    expect(mocks.savePreferences).not.toHaveBeenCalled()

    await user.click(await screen.findByRole('link', { name: 'continue' }))
    await screen.findByText('Where you watch page')
    await user.click(screen.getByRole('link', { name: 'next' }))
    await screen.findByText('Next step')

    expect(mocks.savePreferences).toHaveBeenCalledTimes(1)
  })

  it('saves once even when React mounts twice', async () => {
    renderAt('/onboarding/where-you-watch', { strict: true })

    await screen.findByText('Where you watch page')
    await waitFor(() => expect(mocks.savePreferences).toHaveBeenCalled())
    expect(mocks.savePreferences).toHaveBeenCalledTimes(1)
  })

  it('shows a retry when saving fails, keeps the draft, and saves on retry', async () => {
    const user = userEvent.setup()
    mocks.savePreferences.mockRejectedValueOnce(new Error('network'))
    renderAt('/onboarding/where-you-watch')

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent("We couldn't save your answers")
    expect(alert).not.toHaveTextContent('network')
    expect(useOnboardingStore.getState().draft).toEqual(DRAFT)

    await user.click(screen.getByRole('button', { name: 'Try again' }))

    await waitFor(() =>
      expect(screen.queryByRole('alert')).not.toBeInTheDocument(),
    )
    expect(mocks.savePreferences).toHaveBeenCalledTimes(2)
    expect(useOnboardingStore.getState().draft).toEqual(DRAFT)
  })

  it('sends people without a session to sign up, with no error shown', async () => {
    mocks.getAccessToken.mockResolvedValue(undefined)
    renderAt('/onboarding/where-you-watch')

    expect(await screen.findByText('Sign up page')).toBeInTheDocument()
    expect(mocks.savePreferences).not.toHaveBeenCalled()
    expect(useOnboardingStore.getState().draft).toEqual(DRAFT)
  })

  it('does nothing when there is no draft to save', async () => {
    useOnboardingStore.setState({ draft: DEFAULT_DRAFT })
    renderAt('/onboarding/where-you-watch')

    await screen.findByText('Where you watch page')
    expect(mocks.savePreferences).not.toHaveBeenCalled()
  })
})
