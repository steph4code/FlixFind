import { useState } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { Toggle } from '@/components/toggle'

const meta = {
  title: 'Components/Toggle',
  component: Toggle,
  args: {
    children: "Haven't seen it",
    pressed: false,
    onPressedChange: () => {},
  },
  decorators: [
    (Story) => (
      <div className="w-64">
        <Story />
      </div>
    ),
  ],
} satisfies Meta<typeof Toggle>

export default meta
type Story = StoryObj<typeof meta>

export const Off: Story = {}
export const Pressed: Story = { args: { pressed: true } }
export const IconOnly: Story = {
  args: { 'aria-label': 'Save', children: <span aria-hidden="true">+</span> },
}
export const Disabled: Story = { args: { disabled: true } }

export const Interactive: Story = {
  render: (args) => {
    const [pressed, setPressed] = useState(false)
    return <Toggle {...args} pressed={pressed} onPressedChange={setPressed} />
  },
}
