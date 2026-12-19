import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { TitleCardDto } from '@/lib/api/generated/types.gen'
import { PicksPage } from './picks-page'
import { makeTitle, renderWithRouter } from './test-utils'

const search = vi.hoisted(() => ({
  value: {} as Record<string, unknown>,
  fetchNextPage: vi.fn(),
}))

const searchPages = vi.hoisted(() => vi.fn())
const searchFilters = vi.hoisted(() => ({
  value: { subtitles: 'any' } as Record<string, unknown>,
}))

vi.mock('../hooks/use-search-pages', () => ({
  useSearchPages: (...args: unknown[]) => {
    searchPages(...args)
    return search.value
  },
}))
vi.mock('../hooks/use-search-filters', () => ({
  useSearchFilters: () => searchFilters.value,
}))
vi.mock('../hooks/use-search-text', () => ({ useSearchText: () => 'cozy' }))
const notes = vi.hoisted(() => ({ value: '' }))
vi.mock('../hooks/use-search-notes', () => ({
  useSearchNotes: () => notes.value,
}))
vi.mock('../hooks/use-mood-labels', () => ({
  useMoodLabels: () => ['Cozy'],
}))
vi.mock('../hooks/use-filter-chips', () => ({
  useFilterChips: () => ['Cozy', 'Subtitles are fine', 'IMDb 7+'],
}))
vi.mock('../../onboarding', () => ({
  useMyServices: () => [{ slug: 'netflix', name: 'Netflix' }],
  useWhereStore: () => 'US',
}))
vi.mock('../../reactions', () => ({
  useTitleReaction: () => ({ state: { rating: null }, setRating: vi.fn() }),
}))
vi.mock('../../watchlist', () => ({
  useWatchlist: () => ({ ids: [], has: () => false, toggle: vi.fn() }),
}))

function setSearch(titles: TitleCardDto[], extra = {}) {
  search.value = {
    titles,
    isLoading: false,
    isLoadError: false,
    hasNextPage: false,
    isFetchingNextPage: false,
    fetchNextPage: search.fetchNextPage,
    retry: vi.fn(),
    ...extra,
  }
}
const many = (n: number) =>
  Array.from({ length: n }, (_, i) => makeTitle(i + 1))

/** Sets the clock to a time on a December day, without freezing timers. */
function setClock(hour: number) {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(new Date(2026, 11, 17, hour, 30))
}

afterEach(() => {
  vi.useRealTimers()
})

beforeEach(() => {
  setClock(20)
  search.fetchNextPage.mockReset()
  searchPages.mockReset()
  searchFilters.value = { subtitles: 'any' }
  notes.value = ''
})

describe('PicksPage', () => {
  it('searches with the text, the country and the filters', async () => {
    searchFilters.value = {
      kind: 'tv',
      youngestViewer: '7-9',
      minEpisodes: 10,
      subtitles: 'english',
    }
    setSearch(many(3))
    await renderWithRouter(<PicksPage />)

    expect(searchPages).toHaveBeenCalledWith(
      'cozy',
      'US',
      {
        kind: 'tv',
        youngestViewer: '7-9',
        minEpisodes: 10,
        subtitles: 'english',
      },
      '',
    )
  })

  it('shows the services the person has and the note they typed', async () => {
    notes.value = 'dystopian universe like divergent'
    setSearch(many(3))
    await renderWithRouter(<PicksPage />)

    const services = await screen.findByRole('list', {
      name: 'Your streaming services',
    })
    expect(within(services).getByText('Netflix')).toBeInTheDocument()
    expect(screen.getByText('Your note:')).toBeInTheDocument()
    expect(
      screen.getByText('dystopian universe like divergent'),
    ).toBeInTheDocument()
    expect(searchPages).toHaveBeenCalledWith(
      'cozy',
      'US',
      expect.anything(),
      'dystopian universe like divergent',
    )
  })

  it('leaves out the note line when nothing was typed', async () => {
    setSearch(many(3))
    await renderWithRouter(<PicksPage />)

    await screen.findByRole('heading', { level: 1 })
    expect(screen.queryByText('Your note:')).toBeNull()
  })

  it('shows the heading, subtitle, chips and a link to edit the filters', async () => {
    setSearch(many(12))
    await renderWithRouter(<PicksPage />)

    expect(
      await screen.findByRole('heading', {
        level: 1,
        name: 'Your recommendations for tonight',
      }),
    ).toBeInTheDocument()
    expect(
      screen.getByText(
        'Cozy picks from 2 countries, all on services you have.',
      ),
    ).toBeInTheDocument()
    const chips = within(
      screen.getByRole('list', { name: 'Filters for these picks' }),
    )
    expect(chips.getAllByRole('listitem').map((li) => li.textContent)).toEqual([
      'Cozy',
      'Subtitles are fine',
      'IMDb 7+',
    ])
    expect(screen.getByRole('link', { name: 'Edit filters' })).toHaveAttribute(
      'href',
      '/onboarding/filters',
    )
  })

  it('says today instead of tonight before the evening', async () => {
    setClock(10)
    setSearch(many(12))
    await renderWithRouter(<PicksPage />)

    expect(
      await screen.findByRole('heading', {
        level: 1,
        name: 'Your recommendations',
      }),
    ).toBeInTheDocument()
    expect(screen.getByText('Your top pick today')).toBeInTheDocument()
  })

  it('lists ten picks in order, the first one featured', async () => {
    setSearch(many(12))
    await renderWithRouter(<PicksPage />)

    const list = await screen.findByRole('list', { name: 'Your picks' })
    const picks = Array.from(list.children)
    expect(picks).toHaveLength(10)
    expect(
      within(picks[0] as HTMLElement).getByText('Your top pick tonight'),
    ).toBeInTheDocument()
    expect(
      within(picks[1] as HTMLElement).getByRole('heading', { name: /Title 2/ }),
    ).toBeInTheDocument()
  })

  it('shows the next ten when asked, and then stops offering more', async () => {
    const user = userEvent.setup()
    setSearch(many(20))
    await renderWithRouter(<PicksPage />)

    const list = await screen.findByRole('list', { name: 'Your picks' })
    expect(list.children).toHaveLength(10)
    await user.click(screen.getByRole('button', { name: 'Show 10 more' }))
    expect(list.children).toHaveLength(20)
    expect(
      screen.queryByRole('button', { name: 'Show 10 more' }),
    ).not.toBeInTheDocument()
  })

  it('fetches the next page when it runs past what it has', async () => {
    const user = userEvent.setup()
    setSearch(many(10), { hasNextPage: true })
    await renderWithRouter(<PicksPage />)

    await user.click(
      await screen.findByRole('button', { name: 'Show 10 more' }),
    )
    expect(search.fetchNextPage).toHaveBeenCalledTimes(1)
  })

  it('says so when nothing was found', async () => {
    setSearch([])
    await renderWithRouter(<PicksPage />)

    expect(
      await screen.findByText("We couldn't find anything for those answers"),
    ).toBeInTheDocument()
    expect(screen.queryByRole('list', { name: 'Your picks' })).toBeNull()
    expect(
      screen.queryByRole('button', { name: 'Show 10 more' }),
    ).not.toBeInTheDocument()
    expect(
      screen.getAllByRole('link', { name: 'Edit filters' }).length,
    ).toBeGreaterThan(0)
  })

  it('offers a retry when the search failed', async () => {
    setSearch([], { isLoadError: true })
    await renderWithRouter(<PicksPage />)
    expect(
      await screen.findByRole('button', { name: 'Try again' }),
    ).toBeInTheDocument()
  })

  it('shows the wait while searching', async () => {
    setSearch([], { isLoading: true })
    await renderWithRouter(<PicksPage />)
    expect(await screen.findByRole('status')).toHaveTextContent(
      'Finding your picks',
    )
  })
})
