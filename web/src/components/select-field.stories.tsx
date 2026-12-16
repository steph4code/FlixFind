import type { Meta, StoryObj } from '@storybook/react-vite'
import { useForm } from 'react-hook-form'
import { SelectField } from '@/components/select-field'

type Values = { country: string }

const options = [
  { value: 'NL', label: 'Netherlands' },
  { value: 'US', label: 'United States' },
  { value: 'BR', label: 'Brazil' },
]

type DemoProps = { loading?: boolean; controlClassName?: string }

function Demo({ loading, controlClassName }: DemoProps) {
  const form = useForm<Values>({ defaultValues: { country: '' } })
  return (
    <form className="w-96" noValidate>
      <SelectField
        control={form.control}
        name="country"
        label="Country"
        description="Where you watch."
        placeholder="Choose a country"
        options={options}
        controlClassName={controlClassName}
        fallback={
          loading ? (
            <p className="text-sm text-haze" role="status">
              Loading...
            </p>
          ) : undefined
        }
      />
    </form>
  )
}

const meta = {
  title: 'Components/SelectField',
  component: Demo,
} satisfies Meta<typeof Demo>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const Loading: Story = { args: { loading: true } }
export const NarrowControl: Story = { args: { controlClassName: 'sm:w-48' } }
