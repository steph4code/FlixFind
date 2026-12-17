import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { WatchlistTitleDto } from '@/lib/api/generated/types.gen'
import { useWatchlistViewStore } from '../store'
import { makeSaved, renderWithRouter } from '../test-utils'
import { WatchlistPage } from './watchlist-page'

const query = vi.hoisted(() => ({ value: {} as Record<string, unknown> }))

vi.mock('@tanstack/react-query', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@tanstack/react-query')>()),
  useQuery: () => query.value,
}))
vi.mock('../../onboarding', () => ({
  useMyServices: () => [{ slug: 'netflix', name: 'Netflix' }],
}))
const watchlist = vi.hoisted(() => ({ add: vi.fn(), remove: vi.fn() }))
vi.mock('../hooks/use-watchlist', () => ({
  useWatchlist: () => watchlist,
}))
vi.mock('../../reactions', () => ({
  RATINGS: ['liked', 'okay', 'disliked'],
  useTitleReaction: () => ({
    state: { rating: null, didNotFinish: false },
    isSaveError: false,
    setRating: vi.fn(),
  }),
}))

function setList(data: WatchlistTitleDto[] | undefined, extra = {}) {
  query.value = {
    data,
    isError: false,
    refetch: vi.fn(),
    ...extra,
  }
}

const items = [
  makeSaved(1, { title: 'Alpha', kind: 'tv', serviceSlugs: ['max'] }),
  makeSaved(2, { title: 'Bravo', kind: 'movie', serviceSlugs: ['max'] }),
  makeSaved(3, { title: 'Charlie', kind: 'movie' }),
]

const rowTitles = () =>
  within(screen.getByRole('list', { name: 'Saved titles' }))
    .getAllByRole('heading', { level: 2 })
    .map((h) => h.textContent)

beforeEach(() => {
  useWatchlistViewStore.getState().clearFilters()
  watchlist.add.mockReset()
  watchlist.remove.mockReset()
})

describe('WatchlistPage', () => {
  it('shows the wait while loading', async () => {
    setList(undefined)
    await renderWithRouter(<WatchlistPage />)
    expect(await screen.findByRole('status')).toHaveTextContent(
      'Loading your watchlist',
    )
  })

  it('offers a retry when the list failed to load', async () => {
    const refetch = vi.fn()
    const user = userEvent.setup()
    setList(undefined, { isError: true, refetch })
    await renderWithRouter(<WatchlistPage />)
    await user.click(await screen.findByRole('button', { name: 'Try again' }))
    expect(refetch).toHaveBeenCalledTimes(1)
  })

  it('invites the person to find picks when the list is empty', async () => {
    setList([])
    await renderWithRouter(<WatchlistPage />)
    expect(
      await screen.findByRole('heading', { name: 'Nothing saved yet' }),
    ).toBeInTheDocument()
    expect(screen.queryByRole('list', { name: 'Saved titles' })).toBeNull()
  })

  it('lists the saved titles newest first, with the counts and credits', async () => {
    setList(items)
    await renderWithRouter(<WatchlistPage />)
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Your watchlist' }),
    ).toBeInTheDocument()
    expect(screen.getByText('3 saved · 1 on your services')).toBeInTheDocument()
    expect(rowTitles()).toEqual(['Charlie', 'Bravo', 'Alpha'])
    expect(
      screen.getByText('Streaming data from JustWatch'),
    ).toBeInTheDocument()
  })

  it('filters, then restores everything when the filters are cleared', async () => {
    const user = userEvent.setup()
    setList(items)
    await renderWithRouter(<WatchlistPage />)
    await screen.findByRole('list', { name: 'Saved titles' })

    await user.click(screen.getByRole('radio', { name: 'Movies' }))
    expect(rowTitles()).toEqual(['Charlie', 'Bravo'])

    await user.click(
      screen.getByRole('checkbox', { name: 'Only on my services' }),
    )
    expect(rowTitles()).toEqual(['Charlie'])

    await user.click(screen.getByRole('radio', { name: 'TV shows' }))
    expect(
      screen.getByRole('heading', { name: 'Nothing matches these filters' }),
    ).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Clear filters' }))
    expect(rowTitles()).toEqual(['Charlie', 'Bravo', 'Alpha'])
  })

  describe('Watched it', () => {
    it('removes the title but keeps the row to ask how it was', async () => {
      const user = userEvent.setup()
      setList(items)
      await renderWithRouter(<WatchlistPage />)
      await screen.findByRole('list', { name: 'Saved titles' })

      const row = screen.getByRole('heading', { name: 'Bravo' }).closest('li')!
      await user.click(within(row).getByRole('button', { name: 'Watched it' }))

      expect(watchlist.remove).toHaveBeenCalledWith(2)
      expect(screen.getByRole('status')).toHaveTextContent(
        'Removed Bravo from your watchlist. How was it?',
      )

      // The list has lost the title, as it does once the optimistic change lands. Any re-render shows the row stays.
      setList(items.filter((item) => item.titleId !== 2))
      await user.click(screen.getByRole('button', { name: 'Pick one for me' }))
      const stayed = screen
        .getByRole('heading', { name: 'Bravo' })
        .closest('li')!
      expect(within(stayed).getByText('How was it?')).toBeInTheDocument()
      expect(rowTitles()).toContain('Bravo')
    })
  })

  describe('Remove', () => {
    it('shows undo, and undo puts the title back with its source', async () => {
      const user = userEvent.setup()
      const saved = [makeSaved(1, { title: 'Alpha', source: 'picks' })]
      setList(saved)
      await renderWithRouter(<WatchlistPage />)
      await screen.findByRole('list', { name: 'Saved titles' })

      await user.click(
        screen.getByRole('button', { name: 'Remove Alpha from watchlist' }),
      )
      expect(watchlist.remove).toHaveBeenCalledWith(1)
      expect(screen.getByText('Removed from your watchlist.')).toBeVisible()
      // The last title left still shows its row, not the empty state.
      expect(screen.queryByText('Nothing saved yet')).toBeNull()

      await user.click(
        screen.getByRole('button', { name: 'Undo removing Alpha' }),
      )
      expect(watchlist.add).toHaveBeenCalledWith(1, 'picks')
      expect(screen.getByRole('status')).toHaveTextContent(
        'Put Alpha back on your watchlist.',
      )
    })
  })

  describe('Pick one for me', () => {
    it('focuses and rings a row from the filtered list', async () => {
      const user = userEvent.setup()
      setList(items)
      await renderWithRouter(<WatchlistPage />)
      await screen.findByRole('list', { name: 'Saved titles' })
      await user.click(screen.getByRole('radio', { name: 'TV shows' }))

      await user.click(screen.getByRole('button', { name: 'Pick one for me' }))

      const row = screen.getByRole('heading', { name: 'Alpha' }).closest('li')!
      expect(row).toHaveFocus()
      expect(row).toHaveClass('ring-2')
      expect(screen.getByRole('status')).toHaveTextContent(
        'We picked Alpha for you.',
      )
    })

    it('is not offered when no row is shown', async () => {
      setList([])
      await renderWithRouter(<WatchlistPage />)
      await screen.findByRole('heading', { name: 'Nothing saved yet' })
      expect(
        screen.queryByRole('button', { name: 'Pick one for me' }),
      ).toBeNull()
    })
  })
})
