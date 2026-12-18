import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { SignInForm } from './sign-in-form'

describe('SignInForm', () => {
  it('links errors to their fields and does not submit an empty form', async () => {
    const onSubmit = vi.fn()
    render(<SignInForm onSubmit={onSubmit} />)
    await userEvent.type(screen.getByLabelText('Email'), 'nope')
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(screen.getByLabelText('Email')).toHaveAccessibleDescription(
      'Enter a valid email address.',
    )
    expect(screen.getByLabelText('Password')).toHaveAttribute(
      'aria-invalid',
      'true',
    )
    expect(screen.getByLabelText('Password')).toHaveAccessibleDescription(
      'Enter your password.',
    )
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits the email and password, and shows a server error', async () => {
    const onSubmit = vi.fn()
    render(<SignInForm onSubmit={onSubmit} error="Those don't match." />)
    await userEvent.type(screen.getByLabelText('Email'), 'a@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'hunter22')
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))

    expect(onSubmit).toHaveBeenCalledWith(
      { email: 'a@example.com', password: 'hunter22' },
      expect.anything(),
    )
    expect(screen.getByText("Those don't match.")).toBeInTheDocument()
  })
})
