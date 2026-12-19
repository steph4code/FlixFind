import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Meh, ThumbsDown, ThumbsUp } from 'lucide-react'
import { describe, expect, it, vi } from 'vitest'
import { RatingButtons } from './rating-buttons'

const options = [
  { value: 'liked', label: 'Liked it', icon: ThumbsUp },
  { value: 'okay', label: 'It was okay', icon: Meh },
  { value: 'disliked', label: 'Not for me', icon: ThumbsDown },
]

function Example({ onChange }: { onChange?: (v: string | null) => void }) {
  const [value, setValue] = useState<string | null>(null)
  return (
    <RatingButtons
      aria-label="What did you think of Dark?"
      options={options}
      value={value}
      onValueChange={(next) => {
        setValue(next)
        onChange?.(next)
      }}
      caption={value ?? 'How was what you saw?'}
    />
  )
}

describe('RatingButtons', () => {
  it('shows an option’s tooltip on hover', async () => {
    const user = userEvent.setup()
    render(
      <RatingButtons
        aria-label="What did you think of Dark?"
        options={[{ ...options[0], tooltip: 'Like' }, options[2]]}
        value={null}
        onValueChange={() => {}}
      />,
    )
    await user.hover(screen.getByRole('radio', { name: 'Liked it' }))
    expect(await screen.findByRole('tooltip')).toHaveTextContent('Like')
  })

  it('offers each rating by name in a named group', () => {
    render(<Example />)
    expect(
      screen.getByRole('radiogroup', { name: 'What did you think of Dark?' }),
    ).toBeInTheDocument()
    for (const { label } of options) {
      expect(screen.getByRole('radio', { name: label })).not.toBeChecked()
    }
    expect(screen.getByText('How was what you saw?')).toBeInTheDocument()
  })

  it('chooses one at a time and takes it back when pressed again', async () => {
    const user = userEvent.setup()
    const onChange = vi.fn()
    render(<Example onChange={onChange} />)

    await user.click(screen.getByRole('radio', { name: 'Liked it' }))
    expect(screen.getByRole('radio', { name: 'Liked it' })).toBeChecked()

    await user.click(screen.getByRole('radio', { name: 'It was okay' }))
    expect(screen.getByRole('radio', { name: 'Liked it' })).not.toBeChecked()
    expect(onChange).toHaveBeenLastCalledWith('okay')

    await user.click(screen.getByRole('radio', { name: 'It was okay' }))
    expect(onChange).toHaveBeenLastCalledWith(null)
    expect(screen.getByText('How was what you saw?')).toBeInTheDocument()
  })

  it('does nothing when disabled', async () => {
    const user = userEvent.setup()
    const onChange = vi.fn()
    render(
      <RatingButtons
        aria-label="x"
        options={options}
        value={null}
        onValueChange={onChange}
        disabled
      />,
    )

    await user.click(screen.getByRole('radio', { name: 'Liked it' }))

    expect(onChange).not.toHaveBeenCalled()
  })

  it('shows no caption in icon size', () => {
    render(
      <RatingButtons
        aria-label="What did you think of Dark?"
        options={options}
        value={null}
        onValueChange={() => {}}
        caption="How was what you saw?"
        size="icon"
      />,
    )
    expect(screen.queryByText('How was what you saw?')).not.toBeInTheDocument()
    expect(screen.getByRole('radio', { name: 'Liked it' })).toBeInTheDocument()
  })
})
