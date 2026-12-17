import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { Toggle } from './toggle'

function Example() {
  const [pressed, setPressed] = useState(false)
  return (
    <Toggle pressed={pressed} onPressedChange={setPressed}>
      Haven&apos;t seen it
    </Toggle>
  )
}

describe('Toggle', () => {
  it('is a button that reports whether it is pressed', async () => {
    const user = userEvent.setup()
    render(<Example />)
    const button = screen.getByRole('button', { name: "Haven't seen it" })
    expect(button).toHaveAttribute('aria-pressed', 'false')

    await user.click(button)
    expect(button).toHaveAttribute('aria-pressed', 'true')

    await user.keyboard('{Enter}')
    expect(button).toHaveAttribute('aria-pressed', 'false')
  })

  it('can be named by aria-label when it holds only an icon', () => {
    render(
      <Toggle aria-label="Save" pressed={false} onPressedChange={() => {}}>
        <svg aria-hidden="true" />
      </Toggle>,
    )
    expect(screen.getByRole('button', { name: 'Save' })).toBeInTheDocument()
  })
})
