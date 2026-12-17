import type { Meta, StoryObj } from '@storybook/react-vite'
import { SkeletonTiles } from '@/components/skeleton-tiles'

const meta = {
  title: 'Components/SkeletonTiles',
  component: SkeletonTiles,
} satisfies Meta<typeof SkeletonTiles>

export default meta
type Story = StoryObj<typeof meta>

/** Fills and empties in turn; with reduced motion on, four stay filled. */
export const Default: Story = {}

export const AllEmpty: Story = { args: { filled: 0 } }
export const Five: Story = { args: { count: 5, filled: 2 } }
