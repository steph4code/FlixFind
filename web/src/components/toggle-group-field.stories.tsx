import type { Meta, StoryObj } from '@storybook/react-vite'
import { useForm } from 'react-hook-form'
import { ToggleGroupField } from '@/components/toggle-group-field'

type Values = { moods: string[]; subtitles: 'any' | 'english' }

const moods = [
  { value: 'cozy', label: 'Cozy' },
  { value: 'tense', label: 'Tense' },
  { value: 'mind-bending', label: 'Mind-bending' },
]
const subtitles = [
  { value: 'any', label: 'Any' },
  { value: 'english', label: 'English only' },
] as const

function Demo({
  type,
  loading,
  variant,
}: {
  type: 'multiple' | 'single'
  loading?: boolean
  variant?: 'chip' | 'pill'
}) {
  const form = useForm<Values>({
    defaultValues: { moods: ['cozy'], subtitles: 'any' },
  })
  return (
    <form className="w-96" noValidate>
      {type === 'multiple' ? (
        <ToggleGroupField
          control={form.control}
          name="moods"
          label="Moods"
          type="multiple"
          variant={variant}
          options={moods}
          fallback={
            loading ? (
              <p className="text-sm text-haze" role="status">
                Loading moods...
              </p>
            ) : undefined
          }
        />
      ) : (
        <ToggleGroupField
          control={form.control}
          name="subtitles"
          label="Subtitles"
          description="Pick one."
          type="single"
          variant="segmented"
          options={subtitles}
          controlClassName="sm:w-fit"
        />
      )}
    </form>
  )
}

const meta = {
  title: 'Components/ToggleGroupField',
  component: Demo,
} satisfies Meta<typeof Demo>

export default meta
type Story = StoryObj<typeof meta>

export const Multiple: Story = { args: { type: 'multiple' } }
/** Chips without the tick, for short choices such as "Who's watching". */
export const Pill: Story = { args: { type: 'multiple', variant: 'pill' } }
export const Loading: Story = { args: { type: 'multiple', loading: true } }
export const Single: Story = { args: { type: 'single' } }
