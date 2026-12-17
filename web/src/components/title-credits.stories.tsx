import type { Meta, StoryObj } from '@storybook/react-vite'
import { TitleCredits } from '@/components/title-credits'

const meta = {
  title: 'Components/TitleCredits',
  component: TitleCredits,
} satisfies Meta<typeof TitleCredits>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
