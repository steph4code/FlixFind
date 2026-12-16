import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useForm, useWatch } from 'react-hook-form'
import { describe, expect, it } from 'vitest'
import { SelectField } from '@/components/select-field'

type Values = { country: string }

const options = [
  { value: 'NL', label: 'Netherlands' },
  { value: 'US', label: 'United States' },
]

function Demo({ loading = false }: { loading?: boolean }) {
  const form = useForm<Values>({ defaultValues: { country: '' } })
  const values = useWatch({ control: form.control })
  return (
    <form>
      <SelectField
        control={form.control}
        name="country"
        label="Country"
        placeholder="Choose a country"
        options={options}
        fallback={loading ? <p role="status">Loading...</p> : undefined}
      />
      <output data-testid="value">{values.country}</output>
    </form>
  )
}

describe('SelectField', () => {
  it('labels the select and stores the picked value', async () => {
    render(<Demo />)
    await userEvent.click(screen.getByRole('combobox', { name: 'Country' }))
    await userEvent.click(screen.getByRole('option', { name: 'Netherlands' }))
    expect(screen.getByTestId('value')).toHaveTextContent('NL')
  })

  it('shows the fallback instead of the select and keeps the label', () => {
    render(<Demo loading />)
    expect(screen.getByText('Loading...')).toBeInTheDocument()
    expect(screen.getByText('Country')).toBeInTheDocument()
    expect(screen.queryByRole('combobox')).not.toBeInTheDocument()
  })
})
