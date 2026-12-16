import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { renderHook, waitFor } from '@testing-library/react'
import i18next from 'i18next'
import type { ReactNode } from 'react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { useMoods } from './use-moods'

const tags = vi.hoisted(() => ({
  current: [] as { slug: string; category: string; label: string }[],
}))

vi.mock('../api/queries', () => ({
  moodsQueryOptions: () => ({
    queryKey: ['moods'],
    queryFn: async () => tags.current,
  }),
}))

function wrapper({ children }: { children: ReactNode }) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  return <QueryClientProvider client={client}>{children}</QueryClientProvider>
}

beforeEach(() => {
  tags.current = [
    { slug: 'cozy', category: 'emotional_register', label: 'Cozy' },
    {
      slug: 'heartwarming',
      category: 'emotional_register',
      label: 'Heartwarming',
    },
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
    tags.current = [
      {
        slug: 'only-translated',
        category: 'emotional_register',
        label: 'Cozy',
      },
    ]
    const { result } = renderHook(() => useMoods(), { wrapper })
    await waitFor(() => expect(result.current.data).toBeDefined())
    expect(result.current.data).toEqual([
      { value: 'only-translated', label: 'Snug' },
    ])
  })
})
