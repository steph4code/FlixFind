import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { Switch } from './switch'

function Example({ disabled }: { disabled?: boolean }) {
  const [checked, setChecked] = useState(false)
  return (
    <Switch
      label="Mix in a few surprises"
      description="1 or 2 picks a bit outside your usual taste"
      checked={checked}
      onCheckedChange={setChecked}
      disabled={disabled}
    />
  )
}

describe('Switch', () => {
  it('is a switch named by its label and described by the helper text', () => {
    render(<Example />)
    const control = screen.getByRole('switch', {
      name: 'Mix in a few surprises',
    })
    expect(control).toHaveAccessibleDescription(
      '1 or 2 picks a bit outside your usual taste',
    )
    expect(control).not.toBeChecked()
  })

  it('turns on from a click on the label', async () => {
    render(<Example />)
    await userEvent.click(screen.getByText('Mix in a few surprises'))
    expect(screen.getByRole('switch')).toBeChecked()
  })

  it('turns on and off with the keyboard', async () => {
    render(<Example />)
    await userEvent.tab()
    expect(screen.getByRole('switch')).toHaveFocus()
    await userEvent.keyboard(' ')
    expect(screen.getByRole('switch')).toBeChecked()
    await userEvent.keyboard(' ')
    expect(screen.getByRole('switch')).not.toBeChecked()
  })

  it('does nothing when disabled', async () => {
    render(<Example disabled />)
    await userEvent.click(screen.getByText('Mix in a few surprises'))
    expect(screen.getByRole('switch')).not.toBeChecked()
  })
})
