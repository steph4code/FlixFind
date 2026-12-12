import type { Meta, StoryObj } from '@storybook/react-vite'
import { Badge } from '@/components/badge'

const meta = {
  title: 'Components/Badge',
  component: Badge,
  parameters: { layout: 'padded' },
} satisfies Meta<typeof Badge>

export default meta
type Story = StoryObj<typeof meta>

export const Chip: Story = {
  args: { children: 'Cozy' },
}

export const ChipList: Story = {
  render: () => (
    <ul className="flex flex-wrap gap-2">
      {[
        'Cozy',
        'Subtitles are fine',
        '"Like Succession but less depressing"',
      ].map((label) => (
        <li key={label}>
          <Badge>{label}</Badge>
        </li>
      ))}
    </ul>
  ),
}
