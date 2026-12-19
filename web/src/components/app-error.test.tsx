import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import '@/lib/i18n'
import { AppError } from '@/components/app-error'

vi.mock('@sentry/react', () => ({ captureException: vi.fn() }))

describe('AppError', () => {
  it('shows a translated message and retries', async () => {
    const reset = vi.fn()
    render(<AppError error={new Error('boom')} reset={reset} />)
    expect(
      screen.getByText('Something went wrong on our side. Please try again.'),
    ).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(reset).toHaveBeenCalledOnce()
  })
})
