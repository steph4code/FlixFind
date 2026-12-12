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
import { DEFAULT_DRAFT, useOnboardingStore } from '../store'
import { HomePage } from './home-page'
import { SignUpPage } from './sign-up-page'

vi.mock('../hooks/use-moods', () => ({
  useMoods: () => ({
    isPending: false,
    isError: false,
    data: [
      { value: 'cozy', label: 'Cozy' },
      { value: 'dark', label: 'Dark' },
    ],
  }),
}))

function renderAt(path: string) {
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
        path: '/sign-up',
        component: SignUpPage,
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
    history: createMemoryHistory({ initialEntries: [path] }),
  })
  render(
    <QueryClientProvider client={new QueryClient()}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
  return router
}

describe('SignUpPage', () => {
  beforeEach(() => {
    useOnboardingStore.setState({ draft: DEFAULT_DRAFT })
  })

  it('sends people back to the questions when there are no saved answers', async () => {
    const router = renderAt('/sign-up')
    await screen.findByRole('heading', { name: /ran out of things/i })
    expect(router.state.location.pathname).toBe('/')
  })

  it('shows the saved answers and the current step', async () => {
    useOnboardingStore.setState({
      draft: { moods: ['cozy'], subtitles: 'any', notes: 'Like Succession' },
    })
    renderAt('/sign-up')

    expect(
      await screen.findByRole('heading', { name: 'Create your free account' }),
    ).toBeInTheDocument()
    const answers = screen.getByRole('list', { name: 'Your answers' })
    expect(answers).toHaveTextContent('Cozy')
    expect(answers).toHaveTextContent('Subtitles are fine')
    expect(answers).toHaveTextContent('“Like Succession”')
    expect(screen.getByRole('listitem', { current: 'step' })).toHaveTextContent(
      'Your account',
    )
  })

  it('shows the account card and continues to the next step', async () => {
    useOnboardingStore.setState({
      draft: { moods: ['cozy'], subtitles: 'any', notes: '' },
    })
    const router = renderAt('/sign-up')
    await userEvent.type(await screen.findByLabelText('Email'), 'a@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'long enough')
    await userEvent.click(
      screen.getByRole('button', { name: 'Create account' }),
    )
    await screen.findByText('Where you watch page')
    expect(router.state.location.pathname).toBe('/onboarding/where-you-watch')
    // The draft stays for the later steps.
    expect(useOnboardingStore.getState().draft.moods).toEqual(['cozy'])
  })

  it('links back to the questions to edit the answers', async () => {
    useOnboardingStore.setState({
      draft: { moods: ['cozy'], subtitles: 'any', notes: '' },
    })
    const router = renderAt('/sign-up')
    await userEvent.click(
      await screen.findByRole('link', { name: 'Edit your answers' }),
    )
    await screen.findByRole('heading', { name: /ran out of things/i })
    expect(router.state.location.pathname).toBe('/')
    // The draft is kept, so the form comes back filled in.
    expect(useOnboardingStore.getState().draft.moods).toEqual(['cozy'])
  })
})

describe('HomePage', () => {
  beforeEach(() => {
    useOnboardingStore.setState({ draft: DEFAULT_DRAFT })
  })

  it('opens the sign-up page after the questions are answered', async () => {
    const router = renderAt('/')
    await userEvent.click(await screen.findByRole('button', { name: /cozy/i }))
    await userEvent.click(
      screen.getByRole('button', { name: /create free account/i }),
    )
    await screen.findByRole('heading', { name: 'Create your free account' })
    expect(router.state.location.pathname).toBe('/sign-up')
  })
})
