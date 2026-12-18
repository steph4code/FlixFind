import { useState } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { Slider, type SliderOption } from '@/components/slider'

const ratings: SliderOption<string>[] = [
  { value: 'any', label: 'Any', valueText: 'Any rating' },
  ...[5, 6, 7, 8, 9].map((n) => ({
    value: String(n),
    label: `${n.toFixed(1)}+`,
    valueText: `${n} and up`,
  })),
]

function Demo({ initial, disabled }: { initial: string; disabled?: boolean }) {
  const [value, setValue] = useState(initial)
  return (
    <Slider
      aria-label="Minimum IMDb rating"
      options={ratings}
      value={value}
      onValueChange={setValue}
      disabled={disabled}
    />
  )
}

const meta = {
  title: 'Components/Slider',
  component: Slider,
  decorators: [
    (Story) => (
      <div className="w-80">
        <Story />
      </div>
    ),
  ],
} satisfies Meta<typeof Slider>

export default meta
type Story = StoryObj<typeof meta>

const base = { options: ratings, onValueChange: () => {}, value: 'any' }

export const Any: Story = {
  args: base,
  render: () => <Demo initial="any" />,
}
export const SevenAndUp: Story = {
  args: base,
  render: () => <Demo initial="7" />,
}
export const Disabled: Story = {
  args: base,
  render: () => <Demo initial="7" disabled />,
}
