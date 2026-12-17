import type { Meta, StoryObj } from '@storybook/react-vite'
import { GlobeLoader } from '@/components/globe-loader'

const meta = {
  title: 'Components/GlobeLoader',
  component: GlobeLoader,
} satisfies Meta<typeof GlobeLoader>

export default meta
type Story = StoryObj<typeof meta>

/** The arc turns around the globe; with reduced motion on, it holds still. */
export const Default: Story = {}

export const Large: Story = { args: { className: 'size-72' } }
