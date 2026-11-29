import type { Meta, StoryObj } from '@storybook/react-vite'
import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRouter,
} from '@tanstack/react-router'
import { Link } from '@/components/link'

const meta = {
  title: 'Components/Link',
  component: Link,
  args: { to: '/', children: 'Browse picks' },
  argTypes: {
    appearance: { control: 'inline-radio', options: ['text', 'button'] },
    variant: {
      control: 'inline-radio',
      options: ['primary', 'secondary', 'ghost'],
    },
    size: { control: 'inline-radio', options: ['default', 'header', 'cta'] },
  },
  decorators: [
    // Link needs a router context, so render each story inside a throwaway memory router.
    (Story) => {
      const router = createRouter({
        routeTree: createRootRoute({ component: Story }),
        history: createMemoryHistory({ initialEntries: ['/'] }),
      })
      return <RouterProvider router={router} />
    },
  ],
} satisfies Meta<typeof Link>

export default meta
type Story = StoryObj<typeof meta>

export const Text: Story = { args: { appearance: 'text' } }
export const ButtonPrimary: Story = {
  args: { appearance: 'button', variant: 'primary' },
}
export const ButtonSecondary: Story = {
  args: { appearance: 'button', variant: 'secondary' },
}
export const ButtonGhost: Story = {
  args: { appearance: 'button', variant: 'ghost' },
}
export const ButtonCta: Story = {
  args: { appearance: 'button', size: 'cta' },
}
