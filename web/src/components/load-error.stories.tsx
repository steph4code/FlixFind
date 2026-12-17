import type { Meta, StoryObj } from '@storybook/react-vite'
import { LoadError } from '@/components/load-error'

const meta = {
  title: 'Components/LoadError',
  component: LoadError,
  args: { message: "We couldn't load the moods.", onRetry: () => {} },
} satisfies Meta<typeof LoadError>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
