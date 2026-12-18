import type { Meta, StoryObj } from '@storybook/react-vite'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
} from '@tanstack/react-router'
import { AppHeader } from '@/components/app-header'
import { currentUserQueryKey } from '@/lib/auth/use-current-user'

const paths = ['/', '/onboarding/taste', '/watchlist', '/settings', '/picks']

/** The header reads the signed-in person and renders router Links, so each story gets a throwaway query client and memory router. */
function withHeaderContext(path: string, email?: string) {
  return (Story: () => React.JSX.Element) => {
    const client = new QueryClient()
    client.setQueryData(currentUserQueryKey, { email })
    const root = createRootRoute({ component: Story })
    const router = createRouter({
      routeTree: root.addChildren(
        paths.map((p) => createRoute({ getParentRoute: () => root, path: p })),
      ),
      history: createMemoryHistory({ initialEntries: [path] }),
    })
    return (
      <QueryClientProvider client={client}>
        <RouterProvider router={router} />
      </QueryClientProvider>
    )
  }
}

const meta = {
  title: 'Components/AppHeader',
  component: AppHeader,
  parameters: { layout: 'fullscreen' },
} satisfies Meta<typeof AppHeader>

export default meta
type Story = StoryObj<typeof meta>

export const Home: Story = {
  decorators: [withHeaderContext('/', 'maya@example.com')],
}
export const YourTaste: Story = {
  decorators: [withHeaderContext('/onboarding/taste', 'maya@example.com')],
}
export const Watchlist: Story = {
  decorators: [withHeaderContext('/watchlist', 'maya@example.com')],
}
export const Picks: Story = {
  decorators: [withHeaderContext('/picks', 'maya@example.com')],
}
export const NoEmail: Story = { decorators: [withHeaderContext('/')] }
