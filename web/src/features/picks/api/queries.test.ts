import { beforeEach, describe, expect, it, vi } from 'vitest'
import { buildSearchFilters } from '../search-filters'
import { DEFAULT_FILTERS } from '../../onboarding/filters-store'
import { DEFAULT_TONIGHT } from '../tonight-store'
import { getSearchQueryKey } from './keys'
import { searchInfiniteQueryOptions } from './queries'

const searchTitles = vi.hoisted(() => vi.fn())
vi.mock('@/lib/api/generated/sdk.gen', () => ({ searchTitles }))

const none = { subtitles: 'any' } as const
const kids = buildSearchFilters({
  tonight: { ...DEFAULT_TONIGHT, viewer: 'kids' },
  filters: { ...DEFAULT_FILTERS, youngestViewer: '7-9', minEpisodes: '10' },
  subtitles: 'any',
})

async function sentBody(filters: Parameters<typeof getSearchQueryKey>[2]) {
  searchTitles.mockResolvedValue({ data: { hasMore: false, page: 1 } })
  const options = searchInfiniteQueryOptions('cozy', 'US', filters)
  await (options.queryFn as (c: unknown) => Promise<unknown>)({
    pageParam: 1,
    signal: undefined,
  })
  return (searchTitles.mock.calls[0][0] as { body: unknown }).body
}

beforeEach(() => searchTitles.mockReset())

describe('searchInfiniteQueryOptions', () => {
  it('sends the kids age band and minimum episodes in the body', async () => {
    expect(await sentBody(kids)).toMatchObject({
      text: 'cozy',
      country: 'US',
      youngestViewer: '7-9',
      minEpisodes: 10,
      kind: null,
    })
  })

  it('sends null for filters that are not set', async () => {
    expect(await sentBody(none)).toMatchObject({
      kind: null,
      youngestViewer: null,
      minEpisodes: null,
      subtitles: 'any',
    })
  })

  it('sends the notes trimmed', async () => {
    searchTitles.mockResolvedValue({ data: { hasMore: false, page: 1 } })
    const options = searchInfiniteQueryOptions(
      'cozy',
      'US',
      none,
      ' dystopian ',
    )
    await (options.queryFn as (c: unknown) => Promise<unknown>)({
      pageParam: 1,
      signal: undefined,
    })

    expect(
      (searchTitles.mock.calls[0][0] as { body: unknown }).body,
    ).toMatchObject({ notes: 'dystopian' })
  })

  it('sends null for notes when there are none', async () => {
    expect(await sentBody(none)).toMatchObject({ notes: null })
  })

  it('has a different key when the notes change', () => {
    expect(getSearchQueryKey('cozy', 'US', none, 'dystopian')).not.toEqual(
      getSearchQueryKey('cozy', 'US', none),
    )
  })

  it('has a different key when the age band changes', () => {
    const other = { ...kids, youngestViewer: '10-12' }
    expect(getSearchQueryKey('cozy', 'US', kids)).not.toEqual(
      getSearchQueryKey('cozy', 'US', other),
    )
  })
})
