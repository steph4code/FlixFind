import type { Meta, StoryObj } from '@storybook/react-vite'
import { Label } from '@/components/label'
import { Textarea } from '@/components/textarea'

const meta = {
  title: 'Components/Textarea',
  component: Textarea,
  args: { id: 'about', rows: 4 },
  decorators: [
    (Story) => (
      <div className="grid w-96 gap-2">
        <Label htmlFor="about">Tell us what you like</Label>
        <Story />
      </div>
    ),
  ],
} satisfies Meta<typeof Textarea>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const WithPlaceholder: Story = {
  args: { placeholder: 'Slow-burn thrillers from Korea, nothing too gory' },
}
export const Filled: Story = {
  args: { defaultValue: 'Cosy mysteries I can watch with my mum.' },
}
export const Invalid: Story = { args: { 'aria-invalid': true } }
export const Disabled: Story = { args: { disabled: true } }
