import { useEffect } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { useForm } from 'react-hook-form'
import { FormErrorSummary, FormField } from '@/components/field'
import { Textarea } from '@/components/textarea'

type Values = { about: string }

type DemoProps = {
  error?: string
  optionalText?: string
  description?: string
  showSummary?: boolean
}

function Demo({ error, optionalText, description, showSummary }: DemoProps) {
  const form = useForm<Values>({ defaultValues: { about: '' } })
  const { setError } = form

  useEffect(() => {
    if (error) setError('about', { type: 'manual', message: error })
  }, [error, setError])

  return (
    <form className="grid w-96 gap-4" noValidate>
      {showSummary ? (
        <FormErrorSummary
          title="Fix these before you continue"
          errors={form.formState.errors}
        />
      ) : null}
      <FormField
        control={form.control}
        name="about"
        label="Tell us what you like"
        optionalText={optionalText}
        description={description}
      >
        {({ field, control }) => (
          <Textarea
            {...field}
            id={control.id}
            aria-invalid={control['aria-invalid']}
            aria-describedby={control['aria-describedby']}
            rows={3}
          />
        )}
      </FormField>
    </form>
  )
}

const meta = {
  title: 'Components/Field',
  component: Demo,
} satisfies Meta<typeof Demo>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const Optional: Story = { args: { optionalText: ' (optional)' } }
export const WithDescription: Story = {
  args: { description: 'Genres, moods or titles you loved.' },
}
export const WithError: Story = {
  args: {
    description: 'Genres, moods or titles you loved.',
    error: 'Tell us at least a few words',
  },
}
export const WithErrorSummary: Story = {
  args: { error: 'Tell us at least a few words', showSummary: true },
}
