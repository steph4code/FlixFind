import { useState } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { ToggleGroup } from '@/components/toggle-group'

const moods = [
  { value: 'cosy', label: 'Cosy' },
  { value: 'tense', label: 'Tense' },
  { value: 'funny', label: 'Funny' },
  { value: 'moving', label: 'Moving' },
] as const

type Mood = (typeof moods)[number]['value']
type DemoProps = {
  variant: 'chip' | 'pill' | 'segmented'
  size?: 'default' | 'compact'
  disabled?: boolean
}

function Multiple({ variant, size, disabled }: DemoProps) {
  const [value, setValue] = useState<Mood[]>(['cosy'])
  return (
    <ToggleGroup
      type="multiple"
      aria-label="Moods"
      options={moods}
      value={value}
      onValueChange={setValue}
      variant={variant}
      size={size}
      disabled={disabled}
    />
  )
}

function Single({ variant, disabled }: DemoProps) {
  const [value, setValue] = useState<Mood>('cosy')
  return (
    <ToggleGroup
      type="single"
      aria-label="Mood"
      options={moods}
      value={value}
      onValueChange={setValue}
      variant={variant}
      disabled={disabled}
    />
  )
}

const services = [
  { value: 'netflix', label: 'Netflix', description: 'Subscription' },
  { value: 'prime', label: 'Prime Video', description: 'Subscription' },
  { value: 'disney', label: 'Disney+', description: 'Subscription' },
  { value: 'peacock', label: 'Peacock', description: 'Free with ads' },
  {
    value: 'viki',
    label: 'Rakuten Viki',
    description: 'Free with ads or Viki Pass',
  },
  { value: 'kanopy', label: 'Kanopy', description: 'Free with library card' },
] as const

const longServices = [
  {
    value: 'criterion',
    label:
      'The Criterion Channel Collection of Classic and Contemporary Cinema',
    description: 'Subscription',
  },
  {
    value: 'fandango',
    label: 'Fandango at Home',
    description:
      'Rent or buy individual titles, with new releases available weeks after they leave cinemas',
  },
  { value: 'mubi', label: 'Mubi', description: 'Subscription' },
] as const

function Tiles({
  options,
  initial = [],
  disabled,
}: {
  options: readonly { value: string; label: string; description: string }[]
  initial?: string[]
  disabled?: boolean
}) {
  const [value, setValue] = useState<string[]>(initial)
  return (
    <ToggleGroup
      type="multiple"
      variant="tile"
      aria-label="Your streaming services"
      options={options}
      value={value}
      onValueChange={setValue}
      disabled={disabled}
    />
  )
}

const meta: Meta = {
  title: 'Components/ToggleGroup',
  component: ToggleGroup,
  parameters: { layout: 'padded' },
}

export default meta
type Story = StoryObj

export const ChipMultiple: Story = {
  render: () => <Multiple variant="chip" />,
}
export const ChipSingle: Story = { render: () => <Single variant="chip" /> }
export const PillSingle: Story = { render: () => <Single variant="pill" /> }
export const PillCompact: Story = {
  render: () => <Multiple variant="pill" size="compact" />,
}
export const SegmentedSingle: Story = {
  render: () => <Single variant="segmented" />,
}
export const SegmentedMultiple: Story = {
  render: () => <Multiple variant="segmented" />,
}
export const Disabled: Story = {
  render: () => <Multiple variant="chip" disabled />,
}

export const TileNoneSelected: Story = {
  render: () => <Tiles options={services} />,
}
export const TileSomeSelected: Story = {
  render: () => <Tiles options={services} initial={['netflix', 'viki']} />,
}
export const TileLongNames: Story = {
  render: () => <Tiles options={longServices} initial={['mubi']} />,
}
export const TileLongDescription: Story = {
  render: () => <Tiles options={longServices.slice(1)} />,
}
export const TileDisabled: Story = {
  render: () => <Tiles options={services} initial={['netflix']} disabled />,
}
/** At 320px wide the tiles stack in a single column. */
export const TileNarrow: Story = {
  render: () => (
    <div className="w-[320px]">
      <Tiles options={services} initial={['prime']} />
    </div>
  ),
}
