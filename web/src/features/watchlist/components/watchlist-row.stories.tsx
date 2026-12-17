import type { Meta, StoryObj } from '@storybook/react-vite'
import { WatchlistRow } from './watchlist-row'

const title = {
  titleId: 1,
  kind: 'tv' as const,
  title: "Kim's Convenience",
  year: 2016,
  posterPath: null,
  imdbRating: 8.2,
  imdbVotes: 120000,
  overview: null,
  tagline:
    'A family-run corner store in Toronto. Warm, funny and easy to watch.',
  originCountry: 'CA',
  serviceSlugs: ['netflix'],
  addedAt: '2026-12-03T12:00:00Z',
  source: 'mood:cozy',
}

const meta = {
  title: 'Watchlist/WatchlistRow',
  component: WatchlistRow,
  args: {
    title,
    myServices: [{ slug: 'netflix', name: 'Netflix' }],
    titleName: () => undefined,
    onWatched: () => {},
    onRemove: () => {},
    onUndo: () => {},
    onDismiss: () => {},
  },
  decorators: [
    (Story) => (
      <ul className="max-w-xl">
        <Story />
      </ul>
    ),
  ],
} satisfies Meta<typeof WatchlistRow>

export default meta
type Story = StoryObj<typeof meta>

export const OnMyService: Story = {}

export const NotOnMyServices: Story = { args: { myServices: [] } }

/** The row "Pick one for me" chose. */
export const Highlighted: Story = { args: { highlighted: true } }

/** Right after "Remove": a few seconds to undo. */
export const Removed: Story = { args: { exit: 'removed' } }

/** Right after "Watched it": asks how it was. Needs the reactions API, so the buttons stay disabled in Storybook. */
export const Watched: Story = { args: { exit: 'watched' } }

export const UnknownSource: Story = {
  args: { title: { ...title, source: null, tagline: null } },
}
