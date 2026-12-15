import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { Tooltip } from '@/components/tooltip'

describe('Tooltip', () => {
  it('shows its text when the trigger is hovered', async () => {
    render(
      <Tooltip content="you@example.com">
        <button type="button">Account</button>
      </Tooltip>,
    )
    await userEvent.hover(screen.getByRole('button', { name: 'Account' }))
    expect(await screen.findByRole('tooltip')).toHaveTextContent(
      'you@example.com',
    )
  })

  it('shows its text when the trigger gets keyboard focus', async () => {
    render(
      <Tooltip content="you@example.com">
        <button type="button">Account</button>
      </Tooltip>,
    )
    await userEvent.tab()
    expect(await screen.findByRole('tooltip')).toHaveTextContent(
      'you@example.com',
    )
  })
})
