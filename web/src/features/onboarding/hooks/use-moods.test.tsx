import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { renderHook, waitFor } from '@testing-library/react'
import i18next from 'i18next'
import type { ReactNode } from 'react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { DEFAULT_DRAFT, useOnboardingStore } from '../store'
import { useMoods } from './use-moods'

const tags = vi.hoisted(() => ({
  current: [] as { slug: string; tagType: string; label: string }[],
  fail: false,
}))

vi.mock('../api/queries', () => ({
  moodsQueryOptions: () => ({
    queryKey: ['moods'],
    queryFn: async () => {
      if (tags.fail) throw new Error('offline')
      return tags.current
    },
  }),
}))

function wrapper({ children }: { children: ReactNode }) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  return <QueryClientProvider client={client}>{children}</QueryClientProvider>
}

beforeEach(() => {
  localStorage.clear()
  useOnboardingStore.setState({ draft: DEFAULT_DRAFT })
  tags.fail = false
  tags.current = [
    { slug: 'cozy', tagType: 'mood', label: 'Cozy' },
    { slug: 'heartwarming', tagType: 'mood', label: 'Heartwarming' },
  ]
})

describe('useMoods', () => {
  it('returns toggle options in API order, labelled from the API', async () => {
    const { result } = renderHook(() => useMoods(), { wrapper })
    await waitFor(() => expect(result.current.data).toBeDefined())
    expect(result.current.data).toEqual([
      { value: 'cozy', label: 'Cozy' },
      { value: 'heartwarming', label: 'Heartwarming' },
    ])
  })

  it('prefers a translation keyed by slug over the API label', async () => {
    // A slug no other test uses, so this translation can't leak into them.
    i18next.addResourceBundle(
      'en',
      'common',
      { tags: { 'only-translated': 'Snug' } },
      true,
      true,
    )
    tags.current = [{ slug: 'only-translated', tagType: 'mood', label: 'Cozy' }]
    const { result } = renderHook(() => useMoods(), { wrapper })
    await waitFor(() => expect(result.current.data).toBeDefined())
    expect(result.current.data).toEqual([
      { value: 'only-translated', label: 'Snug' },
    ])
  })

  it('drops saved moods the API no longer offers', async () => {
    useOnboardingStore.getState().setDraft({ moods: ['cozy', 'retired'] })
    const { result } = renderHook(() => useMoods(), { wrapper })
    await waitFor(() => expect(result.current.data).toBeDefined())
    await waitFor(() =>
      expect(useOnboardingStore.getState().draft.moods).toEqual(['cozy']),
    )
  })

  it('keeps saved moods when the request fails, so an outage never wipes the draft', async () => {
    tags.fail = true
    useOnboardingStore.getState().setDraft({ moods: ['cozy'] })
    const { result } = renderHook(() => useMoods(), { wrapper })
    await waitFor(() => expect(result.current.isError).toBe(true))
    expect(useOnboardingStore.getState().draft.moods).toEqual(['cozy'])
  })
})
