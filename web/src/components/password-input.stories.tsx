import type { Meta, StoryObj } from '@storybook/react-vite'
import { PasswordInput } from '@/components/password-input'

const meta = {
  title: 'Components/PasswordInput',
  component: PasswordInput,
  args: { 'aria-label': 'Password', defaultValue: 'a short phrase' },
} satisfies Meta<typeof PasswordInput>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const Invalid: Story = { args: { 'aria-invalid': true } }
