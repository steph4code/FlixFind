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

  it('rejects a single group on an array field and a multiple group on a string field', () => {
    function Wrong() {
      const form = useForm<Values>()
      return (
        <>
          {/* @ts-expect-error moods holds an array, so it can't be a single group */}
          <ToggleGroupField
            control={form.control}
            name="moods"
            label="Moods"
            type="single"
            options={options}
          />
          {/* @ts-expect-error subtitles holds one value, so it can't be a multiple group */}
          <ToggleGroupField
            control={form.control}
            name="subtitles"
            label="Subtitles"
            type="multiple"
            options={subtitleOptions}
          />
        </>
      )
    }
    expect(Wrong).toBeTypeOf('function')
  })

  it('shows the fallback in place of the group and keeps the label', () => {
    function Loading() {
      const form = useForm<Values>({ defaultValues: { moods: [] } })
      return (
        <ToggleGroupField
          control={form.control}
          name="moods"
          label="Moods"
          type="multiple"
          options={options}
          fallback={<p role="status">Loading moods...</p>}
        />
      )
    }
    render(<Loading />)
    expect(screen.getByRole('status')).toHaveTextContent('Loading moods...')
    expect(screen.getByText('Moods')).toBeInTheDocument()
    expect(screen.queryByRole('toolbar')).not.toBeInTheDocument()
  })

  it('reports the new value after setting it, so a choice can be adjusted', async () => {
    function Adjusting() {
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
            variant="pill"
            options={options}
            // Cozy is exclusive.
            onValueChange={(next) =>
              next.includes('cozy') && next.length > 1
                ? form.setValue('moods', ['cozy'])
                : undefined
            }
          />
          <output>{JSON.stringify(values.moods)}</output>
        </form>
      )
    }
    render(<Adjusting />)
    await userEvent.click(screen.getByRole('button', { name: 'Tense' }))
    await userEvent.click(screen.getByRole('button', { name: 'Cozy' }))
    expect(screen.getByRole('status')).toHaveTextContent('["cozy"]')
  })
})
