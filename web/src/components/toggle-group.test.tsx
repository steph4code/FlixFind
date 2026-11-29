import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { ToggleGroup } from '@/components/toggle-group'

const moods = [
  { value: 'cozy', label: 'Cozy' },
  { value: 'dark', label: 'Dark' },
  { value: 'funny', label: 'Funny' },
] as const

type Mood = (typeof moods)[number]['value']

function Moods({ onChange }: { onChange?: (v: Mood[]) => void }) {
  const [value, setValue] = useState<Mood[]>([])
  return (
    <ToggleGroup<Mood>
      type="multiple"
      aria-label="Mood"
      options={moods}
      value={value}
      onValueChange={(v) => {
        setValue(v)
        onChange?.(v)
      }}
    />
  )
}

describe('ToggleGroup multiple', () => {
  it('selects several options and reports them', async () => {
    const onChange = vi.fn()
    render(<Moods onChange={onChange} />)
    await userEvent.click(screen.getByRole('button', { name: 'Cozy' }))
    await userEvent.click(screen.getByRole('button', { name: 'Funny' }))
    expect(onChange).toHaveBeenLastCalledWith(['cozy', 'funny'])
    expect(screen.getByRole('button', { name: 'Cozy' })).toHaveAttribute(
      'aria-pressed',
      'true',
    )
    expect(screen.getByRole('button', { name: 'Dark' })).toHaveAttribute(
      'aria-pressed',
      'false',
    )
  })

  it('toggles with the keyboard', async () => {
    const onChange = vi.fn()
    render(<Moods onChange={onChange} />)
    await userEvent.tab()
    await userEvent.keyboard(' ')
    expect(onChange).toHaveBeenLastCalledWith(['cozy'])
  })
})

describe('ToggleGroup single (segmented)', () => {
  function Subtitles({ onChange }: { onChange: (v: 'any' | 'en') => void }) {
    const [value, setValue] = useState<'any' | 'en'>('any')
    return (
      <ToggleGroup<'any' | 'en'>
        type="single"
        variant="segmented"
        aria-label="Subtitles"
        options={[
          { value: 'any', label: 'Subtitles are fine' },
          { value: 'en', label: 'English-language only' },
        ]}
        value={value}
        onValueChange={(v) => {
          setValue(v)
          onChange(v)
        }}
      />
    )
  }

  it('selects one option and exposes radio semantics', async () => {
    const onChange = vi.fn()
    render(<Subtitles onChange={onChange} />)
    expect(
      screen.getByRole('radiogroup', { name: 'Subtitles' }),
    ).toBeInTheDocument()
    await userEvent.click(
      screen.getByRole('radio', { name: 'English-language only' }),
    )
    expect(onChange).toHaveBeenCalledWith('en')
    expect(
      screen.getByRole('radio', { name: 'English-language only' }),
    ).toBeChecked()
  })

  it('does not clear the selection when the selected option is clicked again', async () => {
    const onChange = vi.fn()
    render(<Subtitles onChange={onChange} />)
    await userEvent.click(
      screen.getByRole('radio', { name: 'Subtitles are fine' }),
    )
    expect(onChange).not.toHaveBeenCalled()
    expect(
      screen.getByRole('radio', { name: 'Subtitles are fine' }),
    ).toBeChecked()
  })
})
