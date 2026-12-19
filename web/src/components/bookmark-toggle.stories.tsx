import { useState } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { BookmarkToggle } from '@/components/bookmark-toggle'

const meta = {
  title: 'Components/BookmarkToggle',
  component: BookmarkToggle,
  args: {
    label: 'Save Dark to watch later',
    pressed: false,
    onPressedChange: () => {},
  },
} satisfies Meta<typeof BookmarkToggle>

export default meta
type Story = StoryObj<typeof meta>

export const Off: Story = {}
export const Saved: Story = {
  args: { pressed: true, label: 'Remove Dark from watch later' },
}
export const Disabled: Story = { args: { disabled: true } }

/** Hover or focus the button to see the hint. */
export const WithTooltip: Story = {
  args: { tooltip: 'Save to watch later' },
}

export const Interactive: Story = {
  render: (args) => {
    const [pressed, setPressed] = useState(false)
    return (
      <BookmarkToggle
        {...args}
        pressed={pressed}
        onPressedChange={setPressed}
      />
    )
  },
}
