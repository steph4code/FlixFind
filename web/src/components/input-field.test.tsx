import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { describe, expect, it } from 'vitest'
import { FormErrorSummary } from '@/components/field'
import { InputField } from '@/components/input-field'

const schema = z.object({
  email: z.email('Enter a valid email'),
  secret: z.string().min(4, 'Too short'),
})
type Values = z.infer<typeof schema>

function Demo() {
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { email: '', secret: '' },
  })
  return (
    <form noValidate onSubmit={form.handleSubmit(() => {})}>
      <FormErrorSummary errors={form.formState.errors} title="Fix these" />
      <InputField
        control={form.control}
        name="email"
        label="Email"
        description="We never share it"
        type="email"
        autoComplete="email"
      />
      <InputField
        control={form.control}
        name="secret"
        label="Secret"
        type="password"
      />
      <button type="submit">Save</button>
    </form>
  )
}

describe('InputField', () => {
  it('labels the input and passes extra props through', () => {
    render(<Demo />)
    const email = screen.getByLabelText('Email')
    expect(email).toHaveAttribute('type', 'email')
    expect(email).toHaveAttribute('autocomplete', 'email')
    expect(email).toHaveAccessibleDescription('We never share it')
  })

  it('marks the input invalid and links the error', async () => {
    render(<Demo />)
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    const email = await screen.findByLabelText('Email')
    expect(email).toHaveAttribute('aria-invalid', 'true')
    expect(email).toHaveAccessibleDescription(
      expect.stringContaining('Enter a valid email'),
    )
    expect(
      screen.getByRole('link', { name: 'Enter a valid email' }),
    ).toHaveAttribute('href', '#field-email')
  })

  it('shows the password toggle for type="password"', async () => {
    render(<Demo />)
    const secret = screen.getByLabelText('Secret')
    expect(secret).toHaveAttribute('type', 'password')
    await userEvent.click(screen.getByRole('button', { name: 'Show password' }))
    expect(secret).toHaveAttribute('type', 'text')
  })

  it('keeps what the person types in the form', async () => {
    render(<Demo />)
    await userEvent.type(screen.getByLabelText('Email'), 'a@example.com')
    expect(screen.getByLabelText('Email')).toHaveValue('a@example.com')
  })
})
