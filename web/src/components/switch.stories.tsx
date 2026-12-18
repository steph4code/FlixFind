import { useState } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { Switch } from '@/components/switch'

const meta = {
  title: 'Components/Switch',
  component: Switch,
  args: {
    label: 'Mix in a few surprises',
    description: '1 or 2 picks a bit outside your usual taste',
    checked: false,
    onCheckedChange: () => {},
  },
  decorators: [
    (Story) => (
      <div className="w-96">
        <Story />
      </div>
    ),
  ],
} satisfies Meta<typeof Switch>

export default meta
type Story = StoryObj<typeof meta>

export const Off: Story = {}
export const On: Story = { args: { checked: true } }
export const Disabled: Story = { args: { disabled: true } }
export const WithoutDescription: Story = { args: { description: undefined } }

export const Interactive: Story = {
  render: (args) => {
    const [checked, setChecked] = useState(true)
    return <Switch {...args} checked={checked} onCheckedChange={setChecked} />
  },
}
