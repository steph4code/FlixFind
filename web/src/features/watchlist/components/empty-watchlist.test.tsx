import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { renderWithRouter } from '../test-utils'
import { EmptyWatchlist } from './empty-watchlist'

describe('EmptyWatchlist', () => {
  it('invites the person to find picks when nothing is saved', async () => {
    await renderWithRouter(<EmptyWatchlist variant="empty" />)
    expect(
      await screen.findByRole('heading', { name: 'Nothing saved yet' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Find my picks' })).toHaveAttribute(
      'href',
      '/',
    )
  })

  it('offers to clear the filters when they hide everything', async () => {
    const user = userEvent.setup()
    const onClear = vi.fn()
    await renderWithRouter(
      <EmptyWatchlist variant="filtered" onClear={onClear} />,
    )
    expect(
      await screen.findByRole('heading', {
        name: 'Nothing matches these filters',
      }),
    ).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Clear filters' }))
    expect(onClear).toHaveBeenCalledTimes(1)
    expect(screen.queryByRole('link')).toBeNull()
  })
})
