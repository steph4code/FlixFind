import { useState } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { Select } from '@/components/select'
import { Label } from '@/components/label'

const fewCountries = [
  { value: 'us', label: 'United States' },
  { value: 'gb', label: 'United Kingdom' },
  { value: 'ca', label: 'Canada' },
  { value: 'au', label: 'Australia' },
] as const

const manyCountries = Array.from({ length: 50 }, (_, i) => ({
  value: `country-${i + 1}`,
  label: `Country ${String(i + 1).padStart(2, '0')}`,
}))

type DemoProps = {
  variant?: 'field' | 'pill'
  options?: readonly { value: string; label: string }[]
  initial?: string
  invalid?: boolean
  disabled?: boolean
}

function Demo({
  variant,
  options = fewCountries,
  initial,
  invalid,
  disabled,
}: DemoProps) {
  const [value, setValue] = useState<string | undefined>(initial)
  return (
    <div className="flex max-w-sm flex-col gap-2">
      <Label htmlFor="country">Country</Label>
      <Select
        variant={variant}
        id="country"
        options={options}
        value={value}
        onValueChange={setValue}
        placeholder="Choose your country"
        aria-invalid={invalid}
        disabled={disabled}
      />
    </div>
  )
}

const meta: Meta = {
  title: 'Components/Select',
  component: Select,
  parameters: { layout: 'padded' },
}

export default meta
type Story = StoryObj

export const Default: Story = { render: () => <Demo /> }
export const WithValue: Story = { render: () => <Demo initial="us" /> }
export const Invalid: Story = { render: () => <Demo invalid /> }
export const Disabled: Story = { render: () => <Demo initial="us" disabled /> }
export const LongList: Story = {
  render: () => <Demo options={manyCountries} />,
}
export const Pill: Story = {
  render: () => <Demo variant="pill" initial="gb" />,
}
export const PillDisabled: Story = {
  render: () => <Demo variant="pill" initial="gb" disabled />,
}
