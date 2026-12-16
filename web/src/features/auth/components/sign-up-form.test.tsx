import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { SignUpForm } from './sign-up-form'

describe('SignUpForm', () => {
  it('shows linked errors and does not submit bad values', async () => {
    const onSubmit = vi.fn()
    render(<SignUpForm onSubmit={onSubmit} />)
    await userEvent.type(screen.getByLabelText('Email'), 'nope')
    await userEvent.type(screen.getByLabelText('Password'), 'short')
    await userEvent.click(
      screen.getByRole('button', { name: 'Create account' }),
    )

    const email = screen.getByLabelText('Email')
    const password = screen.getByLabelText('Password')
    expect(email).toHaveAttribute('aria-invalid', 'true')
    expect(password).toHaveAttribute('aria-invalid', 'true')
    expect(email).toHaveAccessibleDescription('Enter a valid email address.')
    expect(password).toHaveAccessibleDescription(
      expect.stringContaining('Use at least 8 characters.'),
    )
    const summary = screen
      .getByText('Fix these before you continue')
      .closest('[role="alert"]')
    expect(summary).toHaveTextContent('Enter a valid email address.')
    expect(summary).toHaveTextContent('Use at least 8 characters.')
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits email and password when valid', async () => {
    const onSubmit = vi.fn()
    render(<SignUpForm onSubmit={onSubmit} />)
    await userEvent.type(screen.getByLabelText('Email'), 'a@example.com')
    await userEvent.type(screen.getByLabelText('Password'), 'long enough')
    await userEvent.click(
      screen.getByRole('button', { name: 'Create account' }),
    )
    expect(onSubmit).toHaveBeenCalledWith(
      { email: 'a@example.com', password: 'long enough' },
      expect.anything(),
    )
  })

  it('toggles the password visibility', async () => {
    render(<SignUpForm onSubmit={vi.fn()} />)
    const password = screen.getByLabelText('Password')
    expect(password).toHaveAttribute('type', 'password')
    await userEvent.click(screen.getByRole('button', { name: 'Show password' }))
    expect(password).toHaveAttribute('type', 'text')
  })

  it('disables the button while pending', () => {
    render(<SignUpForm onSubmit={vi.fn()} isPending />)
    expect(
      screen.getByRole('button', { name: 'Creating account…' }),
    ).toBeDisabled()
  })

  it('announces a server error', () => {
    render(<SignUpForm onSubmit={vi.fn()} error="Email already registered." />)
    expect(screen.getByRole('alert')).toHaveTextContent(
      'Email already registered.',
    )
  })
})
