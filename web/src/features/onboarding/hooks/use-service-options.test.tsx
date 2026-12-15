import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { renderHook, waitFor } from '@testing-library/react'
import i18next from 'i18next'
import type { ReactNode } from 'react'
import { describe, expect, it, vi } from 'vitest'
import { GRID_SIZE, useServiceOptions } from './use-service-options'

const services = vi.hoisted(() => ({
  current: [] as {
    serviceId: number
    slug: string
    name: string
    accessModel: string
    logoPath: null
  }[],
}))

vi.mock('../api/queries', () => ({
  servicesQueryOptions: (country: string | null) => ({
    queryKey: ['services', country],
    queryFn: async () => services.current,
    enabled: Boolean(country),
  }),
}))

function wrapper({ children }: { children: ReactNode }) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  return <QueryClientProvider client={client}>{children}</QueryClientProvider>
}

const make = (id: number, slug: string, name: string, accessModel: string) => ({
  serviceId: id,
  slug,
  name,
  accessModel,
  logoPath: null,
})

describe('useServiceOptions', () => {
  it('does not load until a country is chosen', () => {
    const { result } = renderHook(() => useServiceOptions(null), { wrapper })
    expect(result.current.fetchStatus).toBe('idle')
  })

  it('splits the list into the grid and the rest, keeping the order', async () => {
    services.current = Array.from({ length: GRID_SIZE + 2 }, (_, i) =>
      make(i + 1, `s-${i + 1}`, `Service ${i + 1}`, 'subscription'),
    )
    const { result } = renderHook(() => useServiceOptions('US'), { wrapper })
    await waitFor(() => expect(result.current.data).toBeDefined())
    const { grid, others, byId } = result.current.data!
    expect(grid).toHaveLength(GRID_SIZE)
    expect(grid[0]).toMatchObject({ id: 1, value: '1', label: 'Service 1' })
    expect(others.map((option) => option.id)).toEqual([13, 14])
    expect(byId.get(14)?.label).toBe('Service 14')
  })

  it('maps the access model to a subtitle', async () => {
    services.current = [
      make(1, 'a', 'A', 'freeWithAds'),
      make(2, 'b', 'B', 'libraryCard'),
      make(3, 'c', 'C', 'rentOrBuy'),
    ]
    const { result } = renderHook(() => useServiceOptions('US'), { wrapper })
    await waitFor(() => expect(result.current.data).toBeDefined())
    expect(result.current.data!.grid.map((o) => o.description)).toEqual([
      'Free with ads',
      'Free with library card',
      'Rent or buy',
    ])
  })

  it('prefers a translation keyed by slug over the API name', async () => {
    i18next.addResourceBundle(
      'en',
      'common',
      { services: { 'only-translated': 'Translated name' } },
      true,
      true,
    )
    services.current = [make(1, 'only-translated', 'API name', 'subscription')]
    const { result } = renderHook(() => useServiceOptions('US'), { wrapper })
    await waitFor(() => expect(result.current.data).toBeDefined())
    expect(result.current.data!.grid[0].label).toBe('Translated name')
  })
})
