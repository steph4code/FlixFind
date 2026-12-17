import type { Meta, StoryObj } from '@storybook/react-vite'
import { useState } from 'react'
import { ALL, type WatchlistSort } from '../watchlist-filters'
import { WatchlistFilters } from './watchlist-filters'

const meta = {
  title: 'Watchlist/WatchlistFilters',
  component: WatchlistFilters,
  args: {
    kind: ALL,
    onlyMine: false,
    country: ALL,
    sort: 'recent',
    countries: ['CA', 'FR', 'KR'],
    onFiltersChange: () => {},
    onSortChange: () => {},
  },
} satisfies Meta<typeof WatchlistFilters>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}

/** Wired to local state so the controls can be tried. */
export const Interactive: Story = {
  render: (args) => {
    const [filters, setFilters] = useState({
      kind: args.kind,
      onlyMine: args.onlyMine,
      country: args.country,
    })
    const [sort, setSort] = useState<WatchlistSort>(args.sort)
    return (
      <WatchlistFilters
        {...args}
        {...filters}
        sort={sort}
        onFiltersChange={(patch) => setFilters((f) => ({ ...f, ...patch }))}
        onSortChange={setSort}
      />
    )
  },
}
