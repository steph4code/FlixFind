import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { makeSaved } from '../test-utils'
import { WatchlistRow } from './watchlist-row'

const reaction = vi.hoisted(() => ({
  state: { rating: null, didNotFinish: false } as {
    rating: string | null
    didNotFinish: boolean
  },
  setRating: vi.fn(),
}))

vi.mock('../../reactions', () => ({
  RATINGS: ['liked', 'okay', 'disliked'],
  useTitleReaction: () => ({
    state: reaction.state,
    isSaveError: false,
    setRating: reaction.setRating,
  }),
}))

const netflix = { slug: 'netflix', name: 'Netflix' }
const names = (id: string) => (id === '7' ? 'Dark' : undefined)

const handlers = () => ({
  onWatched: vi.fn(),
  onRemove: vi.fn(),
  onUndo: vi.fn(),
  onDismiss: vi.fn(),
})

const renderRow = (
  overrides = {},
  services: { slug: string; name: string }[] = [netflix],
  props: Partial<Parameters<typeof WatchlistRow>[0]> = {},
) => {
  const fns = handlers()
  render(
    <ul>
      <WatchlistRow
        title={makeSaved(3, { ...overrides })}
        myServices={services}
        titleName={names}
        {...fns}
        {...props}
      />
    </ul>,
  )
  return fns
}

describe('WatchlistRow', () => {
  it('shows the name, facts and tagline', () => {
    renderRow()
    expect(screen.getByRole('heading', { name: 'Title 3' })).toBeInTheDocument()
    expect(
      screen.getByText('Series · Canada · 2016 · IMDb 8.2'),
    ).toBeInTheDocument()
    expect(screen.getByText('Tagline 3')).toBeInTheDocument()
  })

  it('leaves the tagline out when there is none', () => {
    renderRow({ tagline: null })
    expect(screen.queryByText('Tagline 3')).toBeNull()
  })

  it('says where it streams for the person', () => {
    renderRow()
    expect(screen.getByText('On Netflix')).toBeInTheDocument()
    expect(screen.queryByText('Not on your services')).toBeNull()
  })

  it('says so when none of their services carry it', () => {
    renderRow({}, [{ slug: 'viki', name: 'Viki' }])
    expect(screen.getByText('Not on your services')).toBeInTheDocument()
    expect(screen.queryByText(/^On /)).toBeNull()
  })

  it('shows when it was saved, and from where', () => {
    renderRow({ source: 'liked:7', addedAt: '2026-12-03T12:00:00Z' })
    expect(
      screen.getByText('Saved Dec 3 from: because you liked Dark'),
    ).toBeInTheDocument()
  })

  it('shows only the date when the source is unknown', () => {
    renderRow({ source: null, addedAt: '2026-12-03T12:00:00Z' })
    expect(screen.getByText('Saved Dec 3')).toBeInTheDocument()
  })

  describe('actions', () => {
    it('says it watched it', async () => {
      const user = userEvent.setup()
      const { onWatched } = renderRow()
      await user.click(screen.getByRole('button', { name: 'Watched it' }))
      expect(onWatched).toHaveBeenCalledTimes(1)
    })

    it('removes it, with a name that says which title and a 44px target', async () => {
      const user = userEvent.setup()
      const { onRemove } = renderRow()
      const remove = screen.getByRole('button', {
        name: 'Remove Title 3 from watchlist',
      })
      expect(remove).toHaveClass('w-touch', 'h-touch')
      await user.click(remove)
      expect(onRemove).toHaveBeenCalledTimes(1)
    })

    it('offers undo after a removal, and hides the other actions', async () => {
      const user = userEvent.setup()
      const { onUndo } = renderRow({}, [netflix], { exit: 'removed' })
      expect(screen.getByText('Removed from your watchlist.')).toBeVisible()
      expect(screen.queryByRole('button', { name: 'Watched it' })).toBeNull()
      await user.click(
        screen.getByRole('button', { name: 'Undo removing Title 3' }),
      )
      expect(onUndo).toHaveBeenCalledTimes(1)
    })
  })

  describe('after watching it', () => {
    it('asks how it was and saves the answer, then lets the row go', async () => {
      vi.useFakeTimers({ shouldAdvanceTime: true })
      const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime })
      const { onDismiss } = renderRow({}, [netflix], { exit: 'watched' })

      expect(screen.getByText('How was it?')).toBeInTheDocument()
      await user.click(screen.getByRole('radio', { name: 'Liked it' }))
      expect(reaction.setRating).toHaveBeenCalledWith('liked')

      expect(onDismiss).not.toHaveBeenCalled()
      await vi.advanceTimersByTimeAsync(1500)
      expect(onDismiss).toHaveBeenCalledTimes(1)
      vi.useRealTimers()
    })

    it('lets the row go at once when skipped', async () => {
      const user = userEvent.setup()
      const { onDismiss } = renderRow({}, [netflix], { exit: 'watched' })
      await user.click(screen.getByRole('button', { name: 'Skip' }))
      expect(onDismiss).toHaveBeenCalledTimes(1)
    })
  })

  it('rings the row it was told to highlight, and tells when focus leaves', async () => {
    const user = userEvent.setup()
    const onHighlightEnd = vi.fn()
    renderRow({}, [netflix], { highlighted: true, onHighlightEnd })
    const row = screen.getByRole('listitem')
    expect(row).toHaveClass('ring-2')

    row.focus()
    await user.click(document.body)
    expect(onHighlightEnd).toHaveBeenCalledTimes(1)
  })
})
