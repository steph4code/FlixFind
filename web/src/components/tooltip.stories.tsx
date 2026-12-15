import type { Meta, StoryObj } from '@storybook/react-vite'
import { Button } from '@/components/button'
import { Tooltip } from '@/components/tooltip'

const meta = {
  title: 'Components/Tooltip',
  component: Tooltip,
  args: {
    content: 'you@example.com',
    children: <Button variant="ghost">Account</Button>,
  },
  parameters: { layout: 'centered' },
} satisfies Meta<typeof Tooltip>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
