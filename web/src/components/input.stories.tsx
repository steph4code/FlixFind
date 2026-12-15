import type { Meta, StoryObj } from '@storybook/react-vite'
import { Search } from 'lucide-react'
import { Input } from '@/components/input'

const meta = {
  title: 'Components/Input',
  component: Input,
  args: { 'aria-label': 'Email', placeholder: 'you@example.com' },
} satisfies Meta<typeof Input>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const Invalid: Story = { args: { 'aria-invalid': true } }
export const Disabled: Story = { args: { disabled: true } }
export const WithIcon: Story = {
  args: { leadingIcon: Search, 'aria-label': 'Search', placeholder: 'Search' },
}
/** Pass `rounded-full` for the search-field pill. */
export const Pill: Story = {
  args: {
    leadingIcon: Search,
    className: 'rounded-full',
    'aria-label': 'Search services',
    placeholder: 'Search services',
  },
}
export const InvalidWithIcon: Story = {
  args: { leadingIcon: Search, 'aria-invalid': true },
}
