import type { Meta, StoryObj } from '@storybook/react-vite'
import { useForm } from 'react-hook-form'
import { SliderField } from '@/components/slider-field'
import type { SliderOption } from '@/components/slider'

type Values = { minRating: string }

const options: SliderOption<string>[] = [
  { value: 'any', label: 'Any', valueText: 'Any rating' },
  ...[5, 6, 7, 8, 9].map((n) => ({
    value: String(n),
    label: `${n.toFixed(1)}+`,
    valueText: `${n} and up`,
  })),
]

function Demo({ initial, disabled }: { initial: string; disabled?: boolean }) {
  const form = useForm<Values>({ defaultValues: { minRating: initial } })
  return (
    <form className="w-80" noValidate>
      <SliderField
        control={form.control}
        name="minRating"
        label="Minimum IMDb rating"
        description="Titles below this are left out."
        options={options}
        disabled={disabled}
      />
    </form>
  )
}

const meta = {
  title: 'Components/SliderField',
  component: Demo,
} satisfies Meta<typeof Demo>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = { args: { initial: 'any' } }
export const SevenAndUp: Story = { args: { initial: '7' } }
export const Disabled: Story = { args: { initial: '7', disabled: true } }
