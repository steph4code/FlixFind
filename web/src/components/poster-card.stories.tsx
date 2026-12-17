import type { Meta, StoryObj } from '@storybook/react-vite'
import { PosterCard } from '@/components/poster-card'

const meta = {
  title: 'Components/PosterCard',
  component: PosterCard,
  args: { title: 'Stranger Things' },
  argTypes: {
    gradient: { control: 'inline-radio', options: ['indigo', 'forest'] },
  },
  decorators: [
    (Story) => (
      <div className="w-40">
        <Story />
      </div>
    ),
  ],
} satisfies Meta<typeof PosterCard>

export default meta
type Story = StoryObj<typeof meta>

/** No poster available: the placeholder shows the title on the gradient. */
export const NoPoster: Story = { args: { gradient: 'indigo' } }
export const Forest: Story = {
  args: { title: 'Dark', gradient: 'forest' },
}
export const LongTitle: Story = {
  args: { title: 'The Haunting of Hill House' },
}
export const WithImage: Story = {
  args: {
    title: 'Spider-Man',
    imageUrl: 'https://image.tmdb.org/t/p/w500/3zbb5XD0hEA8IpAcUmv1J9Rej3B.jpg',
  },
}

/** The tag names where a title comes from. */
export const WithTag: Story = {
  args: { title: 'Dark', gradient: 'forest', tag: 'Germany' },
}

/** Set aside, for example when the person says they haven't seen it. */
export const Dimmed: Story = {
  args: { title: 'Squid Game', tag: 'South Korea', dimmed: true },
}
