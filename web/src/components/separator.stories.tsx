import type { Meta, StoryObj } from '@storybook/react-vite'
import { Separator } from '@/components/separator'

const meta = {
  title: 'Components/Separator',
  component: Separator,
  decorators: [
    (Story) => (
      <div className="w-80">
        <Story />
      </div>
    ),
  ],
} satisfies Meta<typeof Separator>

export default meta
type Story = StoryObj<typeof meta>

export const Line: Story = {}
export const WithLabel: Story = { args: { children: 'or use your email' } }
