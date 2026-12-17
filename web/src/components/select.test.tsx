import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useForm } from 'react-hook-form'
import { describe, expect, it, vi } from 'vitest'
import { FormField } from '@/components/field'
import { Select } from '@/components/select'

const countries = [
  { value: 'us', label: 'United States' },
  { value: 'gb', label: 'United Kingdom' },
  { value: 'ca', label: 'Canada' },
] as const

type Country = (typeof countries)[number]['value']

function Demo({
  onChange,
  invalid,
}: {
  onChange?: (v: Country) => void
  invalid?: boolean
}) {
  const [value, setValue] = useState<Country | undefined>()
  return (
    <Select<Country>
      aria-label="Country"
      options={countries}
      value={value}
      placeholder="Choose your country"
      aria-invalid={invalid}
      onValueChange={(v) => {
        setValue(v)
        onChange?.(v)
      }}
    />
  )
}

describe('Select pill variant', () => {
  it('picks an option with the keyboard like the field variant', async () => {
    const onChange = vi.fn()
    render(
      <Select<Country>
        variant="pill"
        aria-label="Country"
        options={countries}
        value="us"
        onValueChange={onChange}
      />,
    )
    const trigger = screen.getByRole('combobox')
    expect(trigger).toHaveClass('rounded-full')
    expect(trigger).not.toHaveClass('w-full')
    await userEvent.tab()
    await userEvent.keyboard('{Enter}')
    await userEvent.click(screen.getByRole('option', { name: 'Canada' }))
    expect(onChange).toHaveBeenCalledWith('ca')
  })
})

describe('Select', () => {
  it('shows the placeholder until something is picked', () => {
    render(<Demo />)
    expect(screen.getByRole('combobox')).toHaveTextContent(
      'Choose your country',
    )
  })

  it('picks an option with the mouse', async () => {
    const onChange = vi.fn()
    render(<Demo onChange={onChange} />)
    await userEvent.click(screen.getByRole('combobox'))
    await userEvent.click(screen.getByRole('option', { name: 'Canada' }))
    expect(onChange).toHaveBeenCalledWith('ca')
    expect(screen.getByRole('combobox')).toHaveTextContent('Canada')
  })

  it('picks an option with the keyboard', async () => {
    const onChange = vi.fn()
    render(<Demo onChange={onChange} />)
    await userEvent.tab()
    expect(screen.getByRole('combobox')).toHaveFocus()
    await userEvent.keyboard('{Enter}')
    await userEvent.keyboard('{ArrowDown}{Enter}')
    expect(onChange).toHaveBeenCalledWith('gb')
    expect(screen.getByRole('combobox')).toHaveTextContent('United Kingdom')
  })

  it('passes aria-invalid through to the trigger', () => {
    render(<Demo invalid />)
    expect(screen.getByRole('combobox')).toHaveAttribute('aria-invalid', 'true')
  })

  it('is disabled when asked', async () => {
    render(
      <Select
        aria-label="Country"
        options={countries}
        onValueChange={() => {}}
        disabled
      />,
    )
    expect(screen.getByRole('combobox')).toBeDisabled()
  })
})

function InField() {
  const form = useForm<{ country: string }>({
    defaultValues: { country: '' },
  })
  return (
    <FormField
      control={form.control}
      name="country"
      label="Country"
      description="We guessed this from your browser."
    >
      {({ field, control }) => (
        <Select
          options={countries}
          value={field.value}
          onValueChange={field.onChange}
          id={control.id}
          aria-invalid={control['aria-invalid']}
          aria-describedby={control['aria-describedby']}
        />
      )}
    </FormField>
  )
}

describe('Select inside FormField', () => {
  it('is named by the label and described by the hint', () => {
    render(<InField />)
    const trigger = screen.getByRole('combobox', { name: 'Country' })
    expect(trigger).toHaveAttribute('id', 'field-country')
    const describedBy = trigger.getAttribute('aria-describedby')
    expect(document.getElementById(describedBy!)).toHaveTextContent(
      'We guessed this from your browser.',
    )
  })
})
