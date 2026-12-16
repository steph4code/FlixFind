import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useForm, useWatch } from 'react-hook-form'
import { describe, expect, it } from 'vitest'
import { ToggleGroupField } from '@/components/toggle-group-field'

type Values = { moods: string[]; subtitles: 'any' | 'english' }

const options = [
  { value: 'cozy', label: 'Cozy' },
  { value: 'tense', label: 'Tense' },
]
const subtitleOptions = [
  { value: 'any', label: 'Any' },
  { value: 'english', label: 'English only' },
] as const

function Demo() {
  const form = useForm<Values>({
    defaultValues: { moods: [], subtitles: 'any' },
  })
  const values = useWatch({ control: form.control })
  return (
    <form>
      <ToggleGroupField
        control={form.control}
        name="moods"
        label="Moods"
        type="multiple"
        options={options}
      />
      <ToggleGroupField
        control={form.control}
        name="subtitles"
        label="Subtitles"
        description="Pick one"
        type="single"
        variant="segmented"
        options={subtitleOptions}
      />
      <output>{JSON.stringify(values)}</output>
    </form>
  )
}

describe('ToggleGroupField', () => {
  it('names each group with its label', () => {
    render(<Demo />)
    // Radix gives a multiple-select group the "toolbar" role.
    expect(screen.getByRole('toolbar', { name: 'Moods' })).toBeInTheDocument()
    expect(
      screen.getByRole('radiogroup', { name: 'Subtitles' }),
    ).toBeInTheDocument()
  })

  it('stores many values for type="multiple"', async () => {
    render(<Demo />)
    await userEvent.click(screen.getByRole('button', { name: 'Cozy' }))
    await userEvent.click(screen.getByRole('button', { name: 'Tense' }))
    expect(screen.getByRole('status')).toHaveTextContent('["cozy","tense"]')
  })

  it('stores one value for type="single" and keeps it when clicked again', async () => {
    render(<Demo />)
    await userEvent.click(screen.getByRole('radio', { name: 'English only' }))
    expect(screen.getByRole('status')).toHaveTextContent(
      '"subtitles":"english"',
    )
    await userEvent.click(screen.getByRole('radio', { name: 'English only' }))
    expect(screen.getByRole('status')).toHaveTextContent(
      '"subtitles":"english"',
    )
  })
})
