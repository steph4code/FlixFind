import type { Meta, StoryObj } from '@storybook/react-vite'
import { Button } from '@/components/button'

const meta = {
  title: 'Components/Button',
  component: Button,
  args: { children: 'Save list' },
  argTypes: {
    variant: {
      control: 'inline-radio',
      options: ['primary', 'secondary', 'light', 'ghost', 'destructive'],
    },
    size: { control: 'inline-radio', options: ['default', 'header', 'cta'] },
  },
} satisfies Meta<typeof Button>

export default meta
type Story = StoryObj<typeof meta>

export const Primary: Story = { args: { variant: 'primary' } }
export const Secondary: Story = { args: { variant: 'secondary' } }
export const Light: Story = {
  args: { variant: 'light', children: 'Continue with Google' },
}
export const Ghost: Story = { args: { variant: 'ghost' } }
export const Destructive: Story = {
  args: { variant: 'destructive', children: 'Delete account' },
}
export const Header: Story = { args: { size: 'header' } }
export const Cta: Story = { args: { size: 'cta', children: 'Find my picks' } }
export const FullWidth: Story = {
  args: { fullWidth: true },
  parameters: { layout: 'padded' },
}
export const Disabled: Story = { args: { disabled: true } }

export const AllVariants: Story = {
  render: () => (
    <div className="grid gap-4">
      {(['primary', 'secondary', 'light', 'ghost', 'destructive'] as const).map(
        (variant) => (
          <div key={variant} className="flex flex-wrap items-center gap-4">
            {(['default', 'header', 'cta'] as const).map((size) => (
              <Button key={size} variant={variant} size={size}>
                {variant} {size}
              </Button>
            ))}
            <Button variant={variant} disabled>
              {variant} disabled
            </Button>
          </div>
        ),
      )}
    </div>
  ),
}
