import type { ComponentProps } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { Label } from '@/components/label'
import { RadioGroup, RadioGroupItem } from '@/components/radio-group'

const options = [
  { value: 'shows', label: 'Shows' },
  { value: 'films', label: 'Films' },
  { value: 'both', label: 'Both' },
]

function Options({
  idPrefix,
  invalid,
  ...props
}: ComponentProps<typeof RadioGroup> & {
  idPrefix: string
  invalid?: boolean
}) {
  return (
    <RadioGroup aria-label="What to watch" {...props}>
      {options.map((o) => (
        <div key={o.value} className="flex items-center gap-3">
          <RadioGroupItem
            value={o.value}
            id={`${idPrefix}-${o.value}`}
            aria-invalid={invalid}
          />
          <Label htmlFor={`${idPrefix}-${o.value}`}>{o.label}</Label>
        </div>
      ))}
    </RadioGroup>
  )
}

const meta = {
  title: 'Components/RadioGroup',
  component: RadioGroup,
} satisfies Meta<typeof RadioGroup>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = { render: () => <Options idPrefix="default" /> }
export const Preselected: Story = {
  render: () => <Options idPrefix="preselected" defaultValue="films" />,
}
export const Disabled: Story = {
  render: () => <Options idPrefix="disabled" defaultValue="shows" disabled />,
}
export const Invalid: Story = {
  render: () => <Options idPrefix="invalid" invalid />,
}
