import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { BookmarkToggle } from './bookmark-toggle'

function Example({ onChange }: { onChange?: (pressed: boolean) => void }) {
  const [pressed, setPressed] = useState(false)
  return (
    <BookmarkToggle
      label="Save Dark to watch later"
      pressed={pressed}
      onPressedChange={(next) => {
        setPressed(next)
        onChange?.(next)
      }}
    />
  )
}

describe('BookmarkToggle', () => {
  it('is a button named by its label that reports whether it is pressed', async () => {
    const user = userEvent.setup()
    const onChange = vi.fn()
    render(<Example onChange={onChange} />)
    const button = screen.getByRole('button', {
      name: 'Save Dark to watch later',
    })
    expect(button).toHaveAttribute('aria-pressed', 'false')

    await user.click(button)
    expect(button).toHaveAttribute('aria-pressed', 'true')
    expect(onChange).toHaveBeenLastCalledWith(true)

    await user.keyboard('{Enter}')
    expect(button).toHaveAttribute('aria-pressed', 'false')
  })

  it('is at least 44px square and hides its icon from screen readers', () => {
    render(<Example />)
    const button = screen.getByRole('button')
    expect(button).toHaveClass('size-touch')
    expect(button.querySelector('svg')).toHaveAttribute('aria-hidden', 'true')
  })

  it('shows its tooltip on hover and keeps the label as its name', async () => {
    const user = userEvent.setup()
    render(
      <BookmarkToggle
        label="Save Dark to watch later"
        tooltip="Save to watch later"
        pressed={false}
        onPressedChange={() => {}}
      />,
    )
    await user.hover(
      screen.getByRole('button', { name: 'Save Dark to watch later' }),
    )
    expect(await screen.findByRole('tooltip')).toHaveTextContent(
      'Save to watch later',
    )
  })

  it('does nothing when disabled', async () => {
    const user = userEvent.setup()
    const onChange = vi.fn()
    render(
      <BookmarkToggle
        label="Save"
        pressed={false}
        onPressedChange={onChange}
        disabled
      />,
    )
    await user.click(screen.getByRole('button', { name: 'Save' }))
    expect(onChange).not.toHaveBeenCalled()
  })
})
