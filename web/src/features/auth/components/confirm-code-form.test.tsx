import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { ConfirmCodeForm } from './confirm-code-form'

function setup(props: Partial<Parameters<typeof ConfirmCodeForm>[0]> = {}) {
  const handlers = {
    onSubmit: vi.fn(),
    onResend: vi.fn(),
    onChangeEmail: vi.fn(),
  }
  render(<ConfirmCodeForm email="a@example.com" {...handlers} {...props} />)
  return handlers
}

describe('ConfirmCodeForm', () => {
  it('says where the code was sent', () => {
    setup()
    expect(screen.getByText(/a@example\.com/)).toBeInTheDocument()
  })

  it('shows a linked error and does not submit a bad code', async () => {
    const { onSubmit } = setup()
    await userEvent.type(screen.getByLabelText('Confirmation code'), '12ab')
    await userEvent.click(screen.getByRole('button', { name: 'Confirm email' }))

    const code = screen.getByLabelText('Confirmation code')
    expect(code).toHaveAttribute('aria-invalid', 'true')
    expect(code).toHaveAccessibleDescription(
      expect.stringContaining('Enter the 6-digit code from your email.'),
    )
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits a valid code', async () => {
    const { onSubmit } = setup()
    await userEvent.type(screen.getByLabelText('Confirmation code'), '123456')
    await userEvent.click(screen.getByRole('button', { name: 'Confirm email' }))
    expect(onSubmit).toHaveBeenCalledWith({ code: '123456' }, expect.anything())
  })

  it('resends the code and lets people change the email', async () => {
    const { onResend, onChangeEmail } = setup()
    await userEvent.click(
      screen.getByRole('button', { name: 'Send a new code' }),
    )
    await userEvent.click(
      screen.getByRole('button', { name: 'Use a different email' }),
    )
    expect(onResend).toHaveBeenCalled()
    expect(onChangeEmail).toHaveBeenCalled()
  })

  it('announces that a new code was sent and a server error', () => {
    setup({ resent: true, error: "That code isn't right." })
    expect(screen.getByRole('status')).toHaveTextContent(
      'We sent you a new code.',
    )
    expect(screen.getByRole('alert')).toHaveTextContent(
      "That code isn't right.",
    )
  })

  it('disables the button while pending', () => {
    setup({ isPending: true })
    expect(screen.getByRole('button', { name: 'Confirming…' })).toBeDisabled()
  })
})
