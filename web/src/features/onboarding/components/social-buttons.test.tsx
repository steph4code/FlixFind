import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { SocialButtons } from './social-buttons'

describe('SocialButtons', () => {
  it('reports which provider was chosen', async () => {
    const onSelect = vi.fn()
    render(<SocialButtons onSelect={onSelect} />)
    await userEvent.click(
      screen.getByRole('button', { name: 'Continue with Google' }),
    )
    await userEvent.click(
      screen.getByRole('button', { name: 'Continue with Apple' }),
    )
    expect(onSelect).toHaveBeenNthCalledWith(1, 'google')
    expect(onSelect).toHaveBeenNthCalledWith(2, 'apple')
  })

  it('can be disabled', () => {
    render(<SocialButtons onSelect={vi.fn()} disabled />)
    expect(
      screen.getByRole('button', { name: 'Continue with Google' }),
    ).toBeDisabled()
  })
})
