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

describe('ToggleGroup single (pill)', () => {
  function Pills() {
    const [value, setValue] = useState<'any' | 'tv'>('any')
    return (
      <ToggleGroup<'any' | 'tv'>
        type="single"
        variant="pill"
        aria-label="Kind"
        options={[
          { value: 'any', label: 'Either' },
          { value: 'tv', label: 'TV shows' },
        ]}
        value={value}
        onValueChange={setValue}
      />
    )
  }

  it('selects one option and shows no tick', async () => {
    render(<Pills />)
    await userEvent.click(screen.getByRole('radio', { name: 'TV shows' }))
    expect(screen.getByRole('radio', { name: 'TV shows' })).toBeChecked()
    expect(
      screen.getByRole('radio', { name: 'TV shows' }).querySelector('svg'),
    ).toBeNull()
  })
})

describe('ToggleGroup tile', () => {
  const services = [
    { value: 'netflix', label: 'Netflix', description: 'Subscription' },
    { value: 'peacock', label: 'Peacock', description: 'Free with ads' },
    { value: 'mubi', label: 'Mubi' },
  ] as const
  type Service = (typeof services)[number]['value']

  function Tiles({
    onChange,
    disabled,
  }: {
    onChange?: (v: Service[]) => void
    disabled?: boolean
  }) {
    const [value, setValue] = useState<Service[]>([])
    return (
      <ToggleGroup<Service>
        type="multiple"
        variant="tile"
        aria-label="Services"
        options={services}
        value={value}
        disabled={disabled}
        onValueChange={(v) => {
          setValue(v)
          onChange?.(v)
        }}
      />
    )
  }

  it('shows the title and the description', () => {
    render(<Tiles />)
    const tile = screen.getByRole('button', { name: /Netflix/ })
    expect(tile).toHaveTextContent('Netflix')
    expect(tile).toHaveTextContent('Subscription')
    expect(screen.getByRole('button', { name: 'Mubi' })).toBeInTheDocument()
  })

  it('lays the tiles out as a grid', () => {
    render(<Tiles />)
    const group = screen.getByRole('toolbar', { name: 'Services' })
    expect(group).toHaveClass('grid', 'grid-cols-1', 'sm:grid-cols-2')
    expect(group).not.toHaveClass('flex')
  })

  it('selects several tiles and announces state through aria-pressed', async () => {
    const onChange = vi.fn()
    render(<Tiles onChange={onChange} />)
    await userEvent.click(screen.getByRole('button', { name: /Netflix/ }))
    await userEvent.click(screen.getByRole('button', { name: /Peacock/ }))
    expect(onChange).toHaveBeenLastCalledWith(['netflix', 'peacock'])
    expect(screen.getByRole('button', { name: /Netflix/ })).toHaveAttribute(
      'aria-pressed',
      'true',
    )
    await userEvent.click(screen.getByRole('button', { name: /Netflix/ }))
    expect(onChange).toHaveBeenLastCalledWith(['peacock'])
  })

  it('toggles with Space and Enter', async () => {
    const onChange = vi.fn()
    render(<Tiles onChange={onChange} />)
    await userEvent.tab()
    await userEvent.keyboard(' ')
    expect(onChange).toHaveBeenLastCalledWith(['netflix'])
    await userEvent.keyboard('{Enter}')
    expect(onChange).toHaveBeenLastCalledWith([])
  })

  it('cannot be toggled when disabled', async () => {
    const onChange = vi.fn()
    render(<Tiles onChange={onChange} disabled />)
    const tile = screen.getByRole('button', { name: /Netflix/ })
    expect(tile).toBeDisabled()
    await userEvent.click(tile)
    expect(onChange).not.toHaveBeenCalled()
  })
})

describe('ToggleGroup compact size', () => {
  function Compact({ size }: { size?: 'default' | 'compact' }) {
    return (
      <ToggleGroup<Mood>
        type="multiple"
        variant="pill"
        size={size}
        aria-label="Mood"
        options={moods}
        value={[]}
        onValueChange={() => {}}
      />
    )
  }

  it('tightens the chips but keeps the touch height', () => {
    render(<Compact size="compact" />)
    const chip = screen.getByRole('button', { name: 'Cozy' })
    expect(chip).toHaveClass('px-3', 'text-sm', 'h-touch')
    expect(chip).not.toHaveClass('px-4')
  })

  it('keeps the default chips roomy', () => {
    render(<Compact />)
    expect(screen.getByRole('button', { name: 'Cozy' })).toHaveClass('px-4')
  })
})
