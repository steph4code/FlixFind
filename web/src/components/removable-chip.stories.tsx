import type { Meta, StoryObj } from '@storybook/react-vite'
import { RemovableChip } from '@/components/removable-chip'

const meta = {
  title: 'Components/RemovableChip',
  component: RemovableChip,
  args: {
    children: "Schitt's Creek",
    removeLabel: "Remove Schitt's Creek",
    onRemove: () => {},
    leading: <span className="block h-7 w-5 rounded-sm bg-poster-forest" />,
  },
} satisfies Meta<typeof RemovableChip>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const WithoutImage: Story = { args: { leading: undefined } }
export const Disabled: Story = { args: { disabled: true } }
