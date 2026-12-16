import type { Meta, StoryObj } from '@storybook/react-vite'
import { FormAlert } from '@/components/form-alert'

const meta = {
  title: 'Components/FormAlert',
  component: FormAlert,
  args: { children: "That code isn't right. Check it and try again." },
} satisfies Meta<typeof FormAlert>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const WithClassName: Story = { args: { className: 'max-w-sm' } }
