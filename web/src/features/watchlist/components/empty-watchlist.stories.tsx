import type { Meta, StoryObj } from '@storybook/react-vite'
import { EmptyWatchlist } from './empty-watchlist'

const meta = {
  title: 'Watchlist/EmptyWatchlist',
  component: EmptyWatchlist,
} satisfies Meta<typeof EmptyWatchlist>

export default meta
type Story = StoryObj<typeof meta>

export const NothingSaved: Story = { args: { variant: 'empty' } }

export const FiltersHideEverything: Story = {
  args: { variant: 'filtered', onClear: () => {} },
}
