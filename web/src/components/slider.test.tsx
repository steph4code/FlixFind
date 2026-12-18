import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { Slider, type SliderOption } from '@/components/slider'

const options: SliderOption<string>[] = [
  { value: 'any', label: 'Any' },
  { value: '6', label: '6.0+', valueText: '6 and up' },
  { value: '7', label: '7.0+', valueText: '7 and up' },
]

function Demo({
  initial = 'any',
  onChange,
}: {
  initial?: string
  onChange?: (value: string) => void
}) {
  const [value, setValue] = useState(initial)
  return (
    <Slider
      aria-label="Minimum rating"
      options={options}
      value={value}
      onValueChange={(next) => {
        setValue(next)
        onChange?.(next)
      }}
    />
  )
}

describe('Slider', () => {
  it('is a named slider that reads "Any" at the low end', () => {
    render(<Demo />)
    const slider = screen.getByRole('slider', { name: 'Minimum rating' })
    expect(slider).toHaveAttribute('aria-valuetext', 'Any')
    expect(slider).toHaveAttribute('aria-valuenow', '0')
  })

  it('shows the current value and speaks it as "7 and up"', () => {
    render(<Demo initial="7" />)
    const slider = screen.getByRole('slider')
    expect(slider).toHaveAttribute('aria-valuetext', '7 and up')
    // Shown once above the track and once at the high end.
    expect(screen.getAllByText('7.0+')).toHaveLength(2)
  })

  it('moves one step per arrow key and reports the option value', async () => {
    const onChange = vi.fn()
    render(<Demo onChange={onChange} />)
    screen.getByRole('slider').focus()
    await userEvent.keyboard('{ArrowRight}')
    expect(onChange).toHaveBeenLastCalledWith('6')
    expect(screen.getByRole('slider')).toHaveAttribute(
      'aria-valuetext',
      '6 and up',
    )
    await userEvent.keyboard('{ArrowLeft}')
    expect(onChange).toHaveBeenLastCalledWith('any')
  })
})
