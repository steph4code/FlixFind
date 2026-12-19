import type { Meta, StoryObj } from '@storybook/react-vite'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRouter,
} from '@tanstack/react-router'
import type { TitleCardDto } from '@/lib/api/generated/types.gen'
import { PicksResults } from './picks-results'

const countries = ['CA', 'FR', 'KR', 'DK', 'JP', 'GB']
const titles: TitleCardDto[] = Array.from({ length: 10 }, (_, i) => ({
  titleId: i + 1,
  kind: i % 3 === 2 ? 'movie' : 'tv',
  title: `Pick number ${i + 1}`,
  year: 2010 + i,
  posterPath: null,
  imdbRating: 7.5 + i / 10,
  imdbVotes: 5000,
  overview:
    'A short, warm description of what this is about, long enough to wrap onto a second or third line in the card.',
  tagline: 'A short hook with a premise. Warm and easy to watch.',
  originCountry: countries[i % countries.length],
  serviceSlugs: i % 2 ? ['netflix'] : ['max'],
}))

const meta = {
  title: 'Picks/PicksResults',
  component: PicksResults,
  parameters: { layout: 'fullscreen' },
  args: {
    titles,
    myServices: [{ slug: 'netflix', name: 'Netflix' }],
    moodLabels: ['Cozy'],
    chips: ['Cozy', 'Subtitles are fine', 'Shows and films', 'IMDb 7+'],
    notes: 'dystopian universe like divergent',
    canShowMore: true,
    isFetchingMore: false,
    onShowMore: () => {},
  },
  decorators: [
    (Story) => {
      const router = createRouter({
        routeTree: createRootRoute({
          component: () => (
            <QueryClientProvider client={new QueryClient()}>
              <Story />
            </QueryClientProvider>
          ),
        }),
        history: createMemoryHistory({ initialEntries: ['/'] }),
      })
      return <RouterProvider router={router} />
    },
  ],
} satisfies Meta<typeof PicksResults>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const LoadingMore: Story = { args: { isFetchingMore: true } }
export const LastPage: Story = { args: { canShowMore: false } }
export const Empty: Story = { args: { titles: [], canShowMore: false } }
