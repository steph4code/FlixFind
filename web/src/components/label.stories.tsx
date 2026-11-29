import type { Meta, StoryObj } from '@storybook/react-vite'
import { Label } from '@/components/label'

const meta = {
  title: 'Components/Label',
  component: Label,
  args: { children: 'What are you in the mood for?' },
} satisfies Meta<typeof Label>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const WithOptionalText: Story = { args: { optionalText: ' (optional)' } }
