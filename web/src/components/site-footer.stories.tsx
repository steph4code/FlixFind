import type { Meta, StoryObj } from '@storybook/react-vite'
import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRouter,
} from '@tanstack/react-router'
import { SiteFooter } from './site-footer'

const meta = {
  title: 'Components/SiteFooter',
  component: SiteFooter,
  decorators: [
    // The footer contains router Links, so render each story inside a throwaway memory router.
    (Story) => {
      const router = createRouter({
        routeTree: createRootRoute({ component: Story }),
        history: createMemoryHistory({ initialEntries: ['/'] }),
      })
      return <RouterProvider router={router} />
    },
  ],
} satisfies Meta<typeof SiteFooter>

export default meta

export const Default: StoryObj<typeof meta> = {}
