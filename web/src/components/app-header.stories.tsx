import type { Meta, StoryObj } from '@storybook/react-vite'
import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRouter,
} from '@tanstack/react-router'
import { AppHeader } from '@/components/app-header'

const meta = {
  title: 'Components/AppHeader',
  component: AppHeader,
  parameters: { layout: 'fullscreen' },
  decorators: [
    // The header contains router Links, so render each story inside a throwaway memory router.
    (Story) => {
      const router = createRouter({
        routeTree: createRootRoute({ component: Story }),
        history: createMemoryHistory({ initialEntries: ['/picks'] }),
      })
      return <RouterProvider router={router} />
    },
  ],
} satisfies Meta<typeof AppHeader>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = { args: { email: 'maya@example.com' } }
export const NoEmail: Story = {}
