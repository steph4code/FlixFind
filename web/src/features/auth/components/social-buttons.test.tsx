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
    expect(onSelect).toHaveBeenCalledWith('google')
  })

  it('only offers Google for now', () => {
    render(<SocialButtons onSelect={vi.fn()} />)
    expect(screen.getAllByRole('button')).toHaveLength(1)
  })

  it('shows the Google icon without adding to the button name', () => {
    render(<SocialButtons onSelect={vi.fn()} />)
    const button = screen.getByRole('button', { name: 'Continue with Google' })
    expect(button.querySelector('svg[aria-hidden="true"]')).not.toBeNull()
  })

  it('can be disabled', () => {
    render(<SocialButtons onSelect={vi.fn()} disabled />)
    expect(
      screen.getByRole('button', { name: 'Continue with Google' }),
    ).toBeDisabled()
  })
})
