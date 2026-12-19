import type { Meta, StoryObj } from '@storybook/react-vite'
import { GoogleIcon } from '@/components/google-icon'

const meta = {
  title: 'Components/GoogleIcon',
  component: GoogleIcon,
  parameters: { layout: 'centered' },
} satisfies Meta<typeof GoogleIcon>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const Large: Story = { args: { className: 'size-10' } }
