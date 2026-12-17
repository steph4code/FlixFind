import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { PicksLoadError } from './load-error'

describe('PicksLoadError', () => {
  it('says what went wrong and offers to try again', async () => {
    const user = userEvent.setup()
    const onRetry = vi.fn()
    render(<PicksLoadError onRetry={onRetry} />)

    expect(
      screen.getByRole('heading', { name: "We couldn't find your picks" }),
    ).toBeInTheDocument()
    expect(screen.getByRole('alert')).toHaveTextContent(/went wrong/i)

    await user.click(screen.getByRole('button', { name: 'Try again' }))
    expect(onRetry).toHaveBeenCalledTimes(1)
  })
})
