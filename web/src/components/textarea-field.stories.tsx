import { useEffect } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { useForm } from 'react-hook-form'
import { TextareaField } from '@/components/textarea-field'

type Values = { notes: string }

type DemoProps = { optionalText?: string; error?: string }

function Demo({ optionalText, error }: DemoProps) {
  const form = useForm<Values>({ defaultValues: { notes: '' } })
  const { setError } = form

  useEffect(() => {
    if (error) setError('notes', { type: 'manual', message: error })
  }, [error, setError])

  return (
    <form className="w-96" noValidate>
      <TextareaField
        control={form.control}
        name="notes"
        label="Anything specific?"
        optionalText={optionalText}
        maxLength={280}
      />
    </form>
  )
}

const meta = {
  title: 'Components/TextareaField',
  component: Demo,
} satisfies Meta<typeof Demo>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const Optional: Story = { args: { optionalText: '(optional)' } }
export const WithError: Story = { args: { error: 'Say a bit more.' } }
