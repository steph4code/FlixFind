import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { Checkbox } from './checkbox'

function Example({
  disabled,
  variant,
}: {
  disabled?: boolean
  variant?: 'tile' | 'inline'
}) {
  const [checked, setChecked] = useState(false)
  return (
    <Checkbox
      label="Didn't finish it"
      checked={checked}
      onCheckedChange={setChecked}
      disabled={disabled}
      variant={variant}
    />
  )
}

describe('Checkbox', () => {
  it('is a checkbox named by its label', () => {
    render(<Example />)
    expect(
      screen.getByRole('checkbox', { name: "Didn't finish it" }),
    ).not.toBeChecked()
  })

  it('ticks when the label text is clicked and unticks again', async () => {
    const user = userEvent.setup()
    render(<Example />)

    await user.click(screen.getByText("Didn't finish it"))
    expect(screen.getByRole('checkbox')).toBeChecked()

    await user.click(screen.getByText("Didn't finish it"))
    expect(screen.getByRole('checkbox')).not.toBeChecked()
  })

  it('ticks with the space key', async () => {
    const user = userEvent.setup()
    render(<Example />)

    await user.tab()
    await user.keyboard(' ')

    expect(screen.getByRole('checkbox')).toBeChecked()
  })

  it('does nothing when disabled', async () => {
    const user = userEvent.setup()
    render(<Example disabled />)

    await user.click(screen.getByText("Didn't finish it"))

    expect(screen.getByRole('checkbox')).not.toBeChecked()
  })

  it('has an inline variant without the tile border that still ticks by label and key', async () => {
    const user = userEvent.setup()
    render(<Example variant="inline" />)

    const label = screen.getByText("Didn't finish it").closest('label')
    expect(label).not.toHaveClass('border-[1.5px]')
    expect(label).not.toHaveClass('w-full')

    await user.click(screen.getByText("Didn't finish it"))
    expect(screen.getByRole('checkbox')).toBeChecked()

    screen.getByRole('checkbox').focus()
    await user.keyboard(' ')
    expect(screen.getByRole('checkbox')).not.toBeChecked()
  })
})
