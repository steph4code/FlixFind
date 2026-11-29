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
type DemoProps = { variant: 'chip' | 'segmented'; disabled?: boolean }

function Multiple({ variant, disabled }: DemoProps) {
  const [value, setValue] = useState<Mood[]>(['cosy'])
  return (
    <ToggleGroup
      type="multiple"
      aria-label="Moods"
      options={moods}
      value={value}
      onValueChange={setValue}
      variant={variant}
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
export const SegmentedSingle: Story = {
  render: () => <Single variant="segmented" />,
}
export const SegmentedMultiple: Story = {
  render: () => <Multiple variant="segmented" />,
}
export const Disabled: Story = {
  render: () => <Multiple variant="chip" disabled />,
}
