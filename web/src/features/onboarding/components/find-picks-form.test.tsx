import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import {
  createMemoryHistory,
  createRootRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { DEFAULT_DRAFT, useOnboardingStore } from '../store'
import { FindPicksForm } from './find-picks-form'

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

function renderForm(onSubmit = vi.fn()) {
  const router = createRouter({
    routeTree: createRootRoute({
      component: () => <FindPicksForm onSubmit={onSubmit} />,
    }),
    history: createMemoryHistory({ initialEntries: ['/'] }),
  })
  render(
    <QueryClientProvider client={new QueryClient()}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
  return onSubmit
}

describe('FindPicksForm', () => {
  beforeEach(() => {
    useOnboardingStore.setState({ draft: DEFAULT_DRAFT })
  })

  it('shows an error when no mood is picked', async () => {
    const onSubmit = renderForm()
    await userEvent.click(
      await screen.findByRole('button', {
        name: /create free account and get my picks/i,
      }),
    )
    expect(
      (await screen.findAllByText('Pick at least one mood.')).length,
    ).toBeGreaterThan(0)
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits the answers and keeps them in the draft', async () => {
    const onSubmit = renderForm()
    await userEvent.click(await screen.findByRole('button', { name: /cozy/i }))
    await userEvent.click(
      screen.getByRole('radio', { name: 'English-language only' }),
    )
    await userEvent.type(
      screen.getByLabelText(/anything else/i),
      'Like Succession',
    )
    await userEvent.click(
      screen.getByRole('button', {
        name: /create free account and get my picks/i,
      }),
    )
    await waitFor(() => expect(onSubmit).toHaveBeenCalled())
    expect(onSubmit.mock.calls[0][0]).toEqual({
      moods: ['cozy'],
      subtitles: 'english',
      notes: 'Like Succession',
    })
    expect(useOnboardingStore.getState().draft.moods).toEqual(['cozy'])
  })

  it('changes the subtitles hint with the choice', async () => {
    renderForm()
    expect(
      await screen.findByText('Picks from any country, in any language'),
    ).toBeInTheDocument()
    await userEvent.click(
      screen.getByRole('radio', { name: 'English-language only' }),
    )
    expect(
      screen.getByText('Picks that are in English, from any country'),
    ).toBeInTheDocument()
  })
})
