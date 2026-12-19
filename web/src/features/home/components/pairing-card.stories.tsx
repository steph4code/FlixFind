import type { Meta, StoryObj } from '@storybook/react-vite'
import { PairingCard } from './pairing-card'

const pairing = {
  pairingId: 1,
  reason:
    'Missing kids, a small town with a secret and a puzzle that keeps folding in.',
  liked: {
    titleId: 10,
    kind: 'tv' as const,
    name: 'Stranger Things',
    year: 2016,
    originCountry: 'US',
    posterPath: null,
  },
  recommended: {
    titleId: 11,
    kind: 'tv' as const,
    title: 'Dark',
    year: 2017,
    posterPath: null,
    imdbRating: 8.7,
    imdbVotes: 480000,
    overview:
      'A puzzle-box mystery that rewards you for paying close attention.',
    tagline: null,
    originCountry: 'DE',
    serviceSlugs: ['netflix'],
    why: null,
  },
}

const meta = {
  title: 'Home/PairingCard',
  component: PairingCard,
  args: {
    pairing,
    streaming: 'Netflix · US',
    saved: false,
    onToggleSaved: () => {},
  },
  decorators: [
    (Story) => (
      <div className="max-w-md">
        <Story />
      </div>
    ),
  ],
} satisfies Meta<typeof PairingCard>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}

export const Saved: Story = { args: { saved: true } }

/** None of the person's services carries it. */
export const NotOnYourServices: Story = {
  args: { streaming: 'Not on your services' },
}

/** For a visitor: one service that carries it, and no save button because saving needs an account. */
export const Visitor: Story = {
  args: { streaming: 'Netflix', saved: undefined, onToggleSaved: undefined },
}
