import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  RouterProvider,
  useNavigate,
} from '@tanstack/react-router'
import {
  autoSignIn,
  confirmSignUp,
  fetchAuthSession,
  getCurrentUser,
  signInWithRedirect,
  signOut,
  signUp,
} from 'aws-amplify/auth'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { DEFAULT_DRAFT, useOnboardingStore } from '../store'
import { FindPicksForm } from './find-picks-form'
import { SignUpPage } from './sign-up-page'

vi.mock('aws-amplify/auth', () => ({
  signUp: vi.fn(),
  confirmSignUp: vi.fn(),
  resendSignUpCode: vi.fn(),
  autoSignIn: vi.fn(),
  signInWithRedirect: vi.fn(),
  getCurrentUser: vi.fn(),
  fetchAuthSession: vi.fn(),
  signOut: vi.fn(),
}))

function awsError(name: string) {
  const error = new Error('raw AWS text')
  error.name = name
  return error
}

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

// Stands in for the home page, which lives in the home feature: the questions, and the headline people are sent back to.
function QuestionsPage() {
  const navigate = useNavigate()
  return (
    <>
      <h1>Ran out of things to watch? The world didn't.</h1>
      <FindPicksForm
        onSubmit={() => void navigate({ to: '/onboarding/account' })}
      />
    </>
  )
}

function renderAt(path: string) {
  const root = createRootRoute()
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({
        getParentRoute: () => root,
        path: '/',
        component: QuestionsPage,
      }),
      createRoute({
        getParentRoute: () => root,
        path: '/onboarding/account',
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
    vi.clearAllMocks()
    // Signed out unless a test says otherwise.
    vi.mocked(getCurrentUser).mockRejectedValue(new Error('not signed in'))
    useOnboardingStore.setState({ draft: DEFAULT_DRAFT })
  })

  it('sends people back to the questions when there are no saved answers', async () => {
    const router = renderAt('/onboarding/account')
    await screen.findByRole('heading', { name: /ran out of things/i })
    expect(router.state.location.pathname).toBe('/')
  })

  it('shows the saved answers and the current step', async () => {
    useOnboardingStore.setState({
      draft: { moods: ['cozy'], subtitles: 'any', notes: 'Like Succession' },
    })
    renderAt('/onboarding/account')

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

  describe('when already signed in', () => {
    beforeEach(() => {
      vi.mocked(getCurrentUser).mockResolvedValue({} as never)
      vi.mocked(fetchAuthSession).mockResolvedValue({
        tokens: { idToken: { payload: { email: 'me@example.com' } } },
      } as never)
      useOnboardingStore.setState({
        draft: { moods: ['cozy'], subtitles: 'any', notes: '' },
      })
    })

    it('shows who is signed in instead of the sign-up form', async () => {
      renderAt('/onboarding/account')
      expect(
        await screen.findByText('Signed in as me@example.com.'),
      ).toBeInTheDocument()
      expect(
        screen.getByRole('heading', { name: "You're signed in" }),
      ).toBeInTheDocument()
      expect(screen.queryByLabelText('Email')).not.toBeInTheDocument()
      expect(
        screen.getByRole('list', { name: 'Your answers' }),
      ).toBeInTheDocument()
    })

    it('continues to the next step', async () => {
      const router = renderAt('/onboarding/account')
      await userEvent.click(
        await screen.findByRole('button', { name: 'Continue' }),
      )
      await screen.findByText('Where you watch page')
      expect(router.state.location.pathname).toBe('/onboarding/where-you-watch')
    })

    it('signs out and shows the sign-up form when they use a different account', async () => {
      vi.mocked(signOut).mockResolvedValue(undefined)
      renderAt('/onboarding/account')
      await userEvent.click(
        await screen.findByRole('button', { name: 'Use a different account' }),
      )
      expect(signOut).toHaveBeenCalledWith({
        global: false,
        oauth: { redirectUrl: 'http://localhost:5173/onboarding/account' },
      })
      expect(await screen.findByLabelText('Email')).toBeInTheDocument()
      expect(
        screen.getByRole('list', { name: 'Your answers' }),
      ).toHaveTextContent('Cozy')
    })
  })

  it('creates the account, confirms the emailed code and continues', async () => {
    vi.mocked(signUp).mockResolvedValue({
      isSignUpComplete: false,
      nextStep: { signUpStep: 'CONFIRM_SIGN_UP' },
    } as never)
    vi.mocked(confirmSignUp).mockResolvedValue({} as never)
    vi.mocked(autoSignIn).mockResolvedValue({ isSignedIn: true } as never)
    useOnboardingStore.setState({
      draft: { moods: ['cozy'], subtitles: 'any', notes: '' },
    })
    const router = renderAt('/onboarding/account')
    await userEvent.type(await screen.findByLabelText('Email'), 'a@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'long enough')
    await userEvent.click(
      screen.getByRole('button', { name: 'Create account' }),
    )
    expect(signUp).toHaveBeenCalledWith({
      username: 'a@example.com',
      password: 'long enough',
      options: { userAttributes: { email: 'a@example.com' }, autoSignIn: true },
    })

    expect(
      await screen.findByRole('heading', { name: 'Check your email' }),
    ).toBeInTheDocument()
    await userEvent.type(screen.getByLabelText('Confirmation code'), '123456')
    await userEvent.click(screen.getByRole('button', { name: 'Confirm email' }))

    await screen.findByText('Where you watch page')
    expect(confirmSignUp).toHaveBeenCalledWith({
      username: 'a@example.com',
      confirmationCode: '123456',
    })
    expect(router.state.location.pathname).toBe('/onboarding/where-you-watch')
    // The draft stays for the later steps.
    expect(useOnboardingStore.getState().draft.moods).toEqual(['cozy'])
  })

  it('shows a translated message when the email is already registered', async () => {
    vi.mocked(signUp).mockRejectedValue(awsError('UsernameExistsException'))
    useOnboardingStore.setState({
      draft: { moods: ['cozy'], subtitles: 'any', notes: '' },
    })
    renderAt('/onboarding/account')
    await userEvent.type(await screen.findByLabelText('Email'), 'a@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'long enough')
    await userEvent.click(
      screen.getByRole('button', { name: 'Create account' }),
    )
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'That email already has an account.',
    )
    expect(screen.queryByText('raw AWS text')).not.toBeInTheDocument()
  })

  it('shows a translated message for a wrong confirmation code', async () => {
    vi.mocked(signUp).mockResolvedValue({
      isSignUpComplete: false,
      nextStep: { signUpStep: 'CONFIRM_SIGN_UP' },
    } as never)
    vi.mocked(confirmSignUp).mockRejectedValue(
      awsError('CodeMismatchException'),
    )
    useOnboardingStore.setState({
      draft: { moods: ['cozy'], subtitles: 'any', notes: '' },
    })
    renderAt('/onboarding/account')
    await userEvent.type(await screen.findByLabelText('Email'), 'a@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'long enough')
    await userEvent.click(
      screen.getByRole('button', { name: 'Create account' }),
    )
    await userEvent.type(
      await screen.findByLabelText('Confirmation code'),
      '000000',
    )
    await userEvent.click(screen.getByRole('button', { name: 'Confirm email' }))
    expect(await screen.findByRole('alert')).toHaveTextContent(
      "That code isn't right.",
    )
  })

  it('starts Google sign-in', async () => {
    vi.mocked(signInWithRedirect).mockResolvedValue(undefined)
    useOnboardingStore.setState({
      draft: { moods: ['cozy'], subtitles: 'any', notes: '' },
    })
    renderAt('/onboarding/account')
    await userEvent.click(
      await screen.findByRole('button', { name: 'Continue with Google' }),
    )
    expect(signInWithRedirect).toHaveBeenCalledWith({
      provider: 'Google',
      options: { prompt: 'SELECT_ACCOUNT' },
    })
  })

  it('links back to the questions to edit the answers', async () => {
    useOnboardingStore.setState({
      draft: { moods: ['cozy'], subtitles: 'any', notes: '' },
    })
    const router = renderAt('/onboarding/account')
    await userEvent.click(
      await screen.findByRole('link', { name: 'Edit your answers' }),
    )
    await screen.findByRole('heading', { name: /ran out of things/i })
    expect(router.state.location.pathname).toBe('/')
    // The draft is kept, so the form comes back filled in.
    expect(useOnboardingStore.getState().draft.moods).toEqual(['cozy'])
  })
})

describe('the questions on the home page', () => {
  beforeEach(() => {
    useOnboardingStore.setState({ draft: DEFAULT_DRAFT })
  })

  it('opens the sign-up page after the questions are answered', async () => {
    const router = renderAt('/')
    await userEvent.click(await screen.findByRole('button', { name: /cozy/i }))
    await userEvent.click(
      screen.getByRole('button', {
        name: /create free account and get my picks/i,
      }),
    )
    await screen.findByRole('heading', { name: 'Create your free account' })
    expect(router.state.location.pathname).toBe('/onboarding/account')
  })
})
