import { useState } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { Meh, ThumbsDown, ThumbsUp } from 'lucide-react'
import { RatingButtons } from '@/components/rating-buttons'

const options = [
  { value: 'liked', label: 'Liked it', icon: ThumbsUp },
  { value: 'okay', label: 'It was okay', icon: Meh },
  { value: 'disliked', label: 'Not for me', icon: ThumbsDown },
] as const

const meta = {
  title: 'Components/RatingButtons',
  component: RatingButtons<string>,
  args: {
    options,
    value: null,
    onValueChange: () => {},
    'aria-label': 'What did you think of Dark?',
    caption: 'How was what you saw?',
  },
  decorators: [
    (Story) => (
      <div className="w-72">
        <Story />
      </div>
    ),
  ],
} satisfies Meta<typeof RatingButtons<string>>

export default meta
type Story = StoryObj<typeof meta>

export const Empty: Story = {}
export const Liked: Story = { args: { value: 'liked', caption: 'Liked it' } }
export const Disabled: Story = { args: { disabled: true } }

/** Pressing the chosen one again takes the answer back. */
export const Interactive: Story = {
  render: (args) => {
    const [value, setValue] = useState<string | null>(null)
    const label = options.find((o) => o.value === value)?.label
    return (
      <RatingButtons
        {...args}
        value={value}
        onValueChange={setValue}
        caption={label ?? 'How was what you saw?'}
      />
    )
  },
}

/** Round 44px buttons with no caption, for cards. */
export const Icon: Story = {
  args: {
    size: 'icon',
    options: [options[0], options[2]],
    value: 'liked',
  },
  decorators: [],
}

/** Hover or focus a button to see its hint. */
export const WithTooltips: Story = {
  args: {
    size: 'icon',
    options: [
      { ...options[0], tooltip: 'Like' },
      { ...options[2], tooltip: 'Not for me' },
    ],
  },
  decorators: [],
}
