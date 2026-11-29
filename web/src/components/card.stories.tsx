import type { Meta, StoryObj } from '@storybook/react-vite'
import {
  Card,
  CardContent,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
} from '@/components/card'

const meta = {
  title: 'Components/Card',
  component: Card,
  parameters: { layout: 'padded' },
} satisfies Meta<typeof Card>

export default meta
type Story = StoryObj<typeof meta>

export const Panel: Story = {
  render: () => (
    <Card className="max-w-md">
      <CardHeader>
        <CardTitle>Find tonight's 10</CardTitle>
        <CardDescription>Pick a mood and we'll do the rest.</CardDescription>
      </CardHeader>
      <CardContent>Card content goes here.</CardContent>
      <CardFooter>Card footer</CardFooter>
    </Card>
  ),
}

export const ContentOnly: Story = {
  render: () => (
    <Card className="max-w-md">
      <CardContent>Just content.</CardContent>
    </Card>
  ),
}
