import { useEffect } from 'react'
import type { Meta, StoryObj } from '@storybook/react-vite'
import { useForm } from 'react-hook-form'
import { InputField } from '@/components/input-field'

type Values = { email: string; password: string }

type DemoProps = {
  type?: 'email' | 'password'
  description?: string
  error?: string
}

function Demo({ type = 'email', description, error }: DemoProps) {
  const form = useForm<Values>({ defaultValues: { email: '', password: '' } })
  const { setError } = form
  const name = type === 'password' ? 'password' : 'email'

  useEffect(() => {
    if (error) setError(name, { type: 'manual', message: error })
  }, [error, name, setError])

  return (
    <form className="w-96" noValidate>
      <InputField
        control={form.control}
        name={name}
        label={type === 'password' ? 'Password' : 'Email'}
        description={description}
        type={type}
      />
    </form>
  )
}

const meta = {
  title: 'Components/InputField',
  component: Demo,
} satisfies Meta<typeof Demo>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}
export const WithDescription: Story = {
  args: { description: 'We only use it to sign you in.' },
}
export const WithError: Story = {
  args: { error: 'Enter a valid email address.' },
}
/** `type="password"` swaps in the show/hide password input. */
export const Password: Story = { args: { type: 'password' } }
