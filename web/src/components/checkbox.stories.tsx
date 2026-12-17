import { useState } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { Checkbox } from '@/components/checkbox'

const meta = {
  title: 'Components/Checkbox',
  component: Checkbox,
  args: {
    label: "Didn't finish it",
    checked: false,
    onCheckedChange: () => {},
  },
  decorators: [
    (Story) => (
      <div className="w-64">
        <Story />
      </div>
    ),
  ],
} satisfies Meta<typeof Checkbox>

export default meta
type Story = StoryObj<typeof meta>

export const Unchecked: Story = {}
export const Checked: Story = { args: { checked: true } }
export const Inline: Story = {
  args: { variant: 'inline', label: 'Only on my services' },
}
export const InlineChecked: Story = {
  args: { variant: 'inline', label: 'Only on my services', checked: true },
}
export const Disabled: Story = { args: { disabled: true } }

export const Interactive: Story = {
  render: (args) => {
    const [checked, setChecked] = useState(false)
    return <Checkbox {...args} checked={checked} onCheckedChange={setChecked} />
  },
}
