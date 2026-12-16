import {
  QueryClient,
  QueryClientProvider,
  useQueryClient,
} from '@tanstack/react-query'
import { act, renderHook, waitFor } from '@testing-library/react'
import type { ReactNode } from 'react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { DEFAULT_WHERE, useWhereStore } from '../where-store'
import { useWhereDefaults } from './use-where-defaults'

const data = vi.hoisted(() => ({
  account: { homeCountry: null } as { homeCountry: string | null },
  accountFails: false,
  countriesFail: false,
  mine: [] as number[],
  services: {} as Record<string, unknown[]>,
}))

vi.mock('../api/queries', () => ({
  accountQueryOptions: () => ({
    queryKey: ['account'],
    queryFn: async () => {
      if (data.accountFails) throw new Error('401')
      return data.account
    },
  }),
  myServicesQueryOptions: () => ({
    queryKey: ['mine'],
    queryFn: async () => ({ serviceIds: data.mine }),
  }),
  countriesQueryOptions: () => ({
    queryKey: ['countries'],
    queryFn: async () => {
      if (data.countriesFail) throw new Error('500')
      return [
        { code: 'US', name: 'United States' },
        { code: 'GB', name: 'United Kingdom' },
      ]
    },
  }),
  servicesQueryOptions: (country: string | null) => ({
    queryKey: ['services', country],
    queryFn: async () => data.services[country ?? ''] ?? [],
  }),
}))

function wrapper({ children }: { children: ReactNode }) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  return <QueryClientProvider client={client}>{children}</QueryClientProvider>
}

function setLanguages(languages: string[]) {
  Object.defineProperty(navigator, 'languages', {
    value: languages,
    configurable: true,
  })
}

async function resolve() {
  const { result } = renderHook(() => useWhereDefaults(), { wrapper })
  await waitFor(() => expect(result.current.data).toBeDefined())
  return result.current.data!
}

beforeEach(() => {
  sessionStorage.clear()
  useWhereStore.setState(DEFAULT_WHERE)
  data.account = { homeCountry: null }
  data.accountFails = false
  data.countriesFail = false
  data.mine = []
  data.services = { US: [{}], GB: [{}] }
  setLanguages(['en-US'])
})

describe('useWhereDefaults', () => {
  it("uses this session's draft first", async () => {
    useWhereStore.setState({
      homeCountry: 'GB',
      serviceIds: [4],
      countryGuessed: false,
    })
    data.account = { homeCountry: 'US' }
    expect(await resolve()).toEqual({
      homeCountry: 'GB',
      serviceIds: [4],
      guessed: false,
    })
  })

  it('then uses the saved account', async () => {
    data.account = { homeCountry: 'GB' }
    data.mine = [7, 8]
    expect(await resolve()).toEqual({
      homeCountry: 'GB',
      serviceIds: [7, 8],
      guessed: false,
    })
  })

  it('then guesses from the browser languages', async () => {
    expect(await resolve()).toEqual({
      homeCountry: 'US',
      serviceIds: [],
      guessed: true,
    })
  })

  it('fails when the saved account cannot be read, instead of guessing over it', async () => {
    data.accountFails = true
    const { result } = renderHook(() => useWhereDefaults(), { wrapper })
    await waitFor(() => expect(result.current.isError).toBe(true))
    expect(result.current.data).toBeUndefined()
  })

  it('retries the failed read', async () => {
    data.accountFails = true
    const { result } = renderHook(() => useWhereDefaults(), { wrapper })
    await waitFor(() => expect(result.current.isError).toBe(true))
    data.accountFails = false
    data.account = { homeCountry: 'GB' }
    act(() => result.current.retry())
    await waitFor(() => expect(result.current.data?.homeCountry).toBe('GB'))
  })

  it('keeps the defaults when a later refetch fails', async () => {
    const { result } = renderHook(
      () => ({ defaults: useWhereDefaults(), client: useQueryClient() }),
      { wrapper },
    )
    await waitFor(() => expect(result.current.defaults.data).toBeDefined())
    data.accountFails = true
    await act(() =>
      result.current.client.refetchQueries({ queryKey: ['account'] }),
    )
    await waitFor(() =>
      expect(result.current.client.getQueryState(['account'])?.status).toBe(
        'error',
      ),
    )
    // Let the hook re-render with the failed refetch before checking it.
    await act(() => new Promise((resolve) => setTimeout(resolve, 0)))
    expect(result.current.defaults.isError).toBe(false)
    expect(result.current.defaults.data).toEqual({
      homeCountry: 'US',
      serviceIds: [],
      guessed: true,
    })
  })

  it('does not read the account when the draft already has a country', async () => {
    useWhereStore.setState({
      homeCountry: 'GB',
      serviceIds: [],
      countryGuessed: false,
    })
    data.accountFails = true
    const { result } = renderHook(() => useWhereDefaults(), { wrapper })
    expect(result.current.isPending).toBe(false)
    expect(result.current.data?.homeCountry).toBe('GB')
  })

  it('still resolves with no guess when the countries cannot be loaded', async () => {
    data.countriesFail = true
    expect(await resolve()).toEqual({
      homeCountry: null,
      serviceIds: [],
      guessed: false,
    })
  })

  it('does not guess a country that has no services', async () => {
    data.services = { US: [], GB: [{}] }
    expect(await resolve()).toEqual({
      homeCountry: null,
      serviceIds: [],
      guessed: false,
    })
  })

  it('leaves the country empty when the region is unknown', async () => {
    setLanguages(['en-NZ'])
    expect((await resolve()).homeCountry).toBeNull()
  })
})
