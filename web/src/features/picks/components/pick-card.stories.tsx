import type { Meta, StoryObj } from '@storybook/react-vite'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { PickCard } from './pick-card'

const title = {
  titleId: 1,
  kind: 'tv' as const,
  title: "Kim's Convenience",
  year: 2016,
  posterPath: null,
  imdbRating: 8.2,
  imdbVotes: 120000,
  overview:
    'A family business full of power struggles, like Succession, except everyone here would take a bullet for each other.',
  tagline:
    'A family-run corner store in Toronto. Warm, funny and easy to watch.',
  originCountry: 'CA',
  serviceSlugs: ['netflix'],
}

const meta = {
  title: 'Picks/PickCard',
  component: PickCard,
  args: {
    title,
    rank: 2,
    myServices: [{ slug: 'netflix', name: 'Netflix' }],
  },
  decorators: [
    // The buttons read the person's reactions and watchlist, so give them a client. With no server they stay disabled.
    (Story) => (
      <QueryClientProvider client={new QueryClient()}>
        <ol className="max-w-sm">
          <Story />
        </ol>
      </QueryClientProvider>
    ),
  ],
} satisfies Meta<typeof PickCard>

export default meta
type Story = StoryObj<typeof meta>

export const Regular: Story = {}
export const WithWhy: Story = {
  args: {
    title: {
      ...title,
      why: 'Warm and funny like Gilmore Girls, which you liked, with a family at its heart.',
    },
  },
}
export const Featured: Story = {
  args: { rank: 1, featured: true },
  decorators: [
    (Story) => (
      <div className="w-[60rem] max-w-full">
        <Story />
      </div>
    ),
  ],
}
export const NotOnYourServices: Story = { args: { myServices: [] } }
export const LongTitle: Story = {
  args: {
    title: {
      ...title,
      title: 'Kantaro: The Sweet Tooth Salaryman and the Very Long Name',
    },
  },
}
