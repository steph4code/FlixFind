import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { PickCard } from './pick-card'
import { makeTitle, renderWithRouter } from './test-utils'

const reaction = vi.hoisted(() => ({
  state: { rating: null as string | null } as
    { rating: string | null } | undefined,
  setRating: vi.fn(),
}))
const watchlist = vi.hoisted(() => ({
  ids: [] as number[] | undefined,
  saved: false,
  toggle: vi.fn(),
}))

vi.mock('../../reactions', () => ({
  useTitleReaction: () => reaction,
}))
vi.mock('../../watchlist', () => ({
  useWatchlist: () => ({
    ids: watchlist.ids,
    has: () => watchlist.saved,
    toggle: watchlist.toggle,
  }),
}))

const netflix = { slug: 'netflix', name: 'Netflix' }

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
  reaction.state = { rating: null }
  reaction.setRating.mockReset()
  watchlist.ids = []
  watchlist.saved = false
  watchlist.toggle.mockReset()
})

const renderCard = (props: Partial<Parameters<typeof PickCard>[0]> = {}) =>
  renderWithRouter(
    <ol>
      <PickCard
        title={makeTitle(1, { title: "Kim's Convenience" })}
        rank={1}
        myServices={[netflix]}
        {...props}
      />
    </ol>,
  )

describe('PickCard', () => {
  it('shows the rank, name, facts and tagline', async () => {
    await renderCard()
    expect(
      await screen.findByRole('heading', { name: /Kim's Convenience/ }),
    ).toBeInTheDocument()
    expect(
      screen.getByText('Series · Canada · 2016 · IMDb 8.2'),
    ).toBeInTheDocument()
    expect(screen.getByText('Tagline 1')).toBeInTheDocument()
    expect(screen.queryByText('Overview 1')).not.toBeInTheDocument()
  })

  it('says why the title was picked, with a label for a screen reader', async () => {
    await renderCard({
      title: makeTitle(1, { why: 'Cozy like Gilmore Girls, which you liked.' }),
    })
    const why = await screen.findByText(
      'Cozy like Gilmore Girls, which you liked.',
    )
    expect(why.closest('p')).toHaveTextContent(
      'Why it was picked: Cozy like Gilmore Girls, which you liked.',
    )
  })

  it('shows no why line when none was written', async () => {
    await renderCard({ title: makeTitle(1, { why: null }) })
    await screen.findByRole('heading', { name: /Title 1|Kim's Convenience/ })
    expect(screen.queryByText(/Why it was picked/)).not.toBeInTheDocument()
  })

  it('shows no hook line when the title has no tagline yet', async () => {
    await renderCard({ title: makeTitle(1, { tagline: null }) })
    await screen.findByRole('heading', { name: /Title 1|Kim's Convenience/ })
    expect(screen.queryByText('Tagline 1')).not.toBeInTheDocument()
    expect(screen.queryByText('Overview 1')).not.toBeInTheDocument()
  })

  it('labels the top pick', async () => {
    await renderCard({ featured: true })
    expect(await screen.findByText('Your top pick tonight')).toBeInTheDocument()
  })

  it('names a service the person has', async () => {
    await renderCard()
    expect(await screen.findByText('On Netflix')).toBeInTheDocument()
  })

  it('says nothing about services when the person has none of them', async () => {
    await renderCard({ myServices: [{ slug: 'max', name: 'Max' }] })
    await screen.findByRole('heading')
    expect(screen.queryByText(/^On /)).not.toBeInTheDocument()
  })

  it('shows the poster fallback when there is no poster', async () => {
    await renderCard()
    expect(await screen.findByText('No poster available')).toBeInTheDocument()
  })

  it('likes and dislikes', async () => {
    const user = userEvent.setup()
    await renderCard()
    await user.click(
      await screen.findByRole('radio', { name: "Like Kim's Convenience" }),
    )
    expect(reaction.setRating).toHaveBeenLastCalledWith('liked')
    await user.click(
      screen.getByRole('radio', { name: "Not for me: Kim's Convenience" }),
    )
    expect(reaction.setRating).toHaveBeenLastCalledWith('disliked')
  })

  it('clears a rating when it is pressed again', async () => {
    const user = userEvent.setup()
    reaction.state = { rating: 'liked' }
    await renderCard()
    const like = await screen.findByRole('radio', {
      name: "Like Kim's Convenience",
    })
    expect(like).toBeChecked()
    await user.click(like)
    expect(reaction.setRating).toHaveBeenLastCalledWith(null)
  })

  it('saves to watch later, and takes it back', async () => {
    const user = userEvent.setup()
    await renderCard()
    const save = await screen.findByRole('button', {
      name: "Save Kim's Convenience to watch later",
    })
    expect(save).toHaveAttribute('aria-pressed', 'false')
    await user.click(save)
    expect(watchlist.toggle).toHaveBeenCalledWith(1, 'picks')
  })

  it('shows a saved title as pressed', async () => {
    watchlist.saved = true
    await renderCard()
    expect(
      await screen.findByRole('button', {
        name: "Save Kim's Convenience to watch later",
      }),
    ).toHaveAttribute('aria-pressed', 'true')
  })

  it('disables the buttons until the answers load', async () => {
    reaction.state = undefined
    watchlist.ids = undefined
    await renderCard()
    expect(
      await screen.findByRole('button', {
        name: "Save Kim's Convenience to watch later",
      }),
    ).toBeDisabled()
  })
})
