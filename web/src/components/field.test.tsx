import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { describe, expect, it } from 'vitest'
import { FormErrorSummary, FormField } from '@/components/field'
import { Textarea } from '@/components/textarea'

const schema = z.object({ note: z.string().min(3, 'Tell us a little more') })
type Values = z.infer<typeof schema>

function Demo() {
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { note: '' },
  })
  return (
    <form onSubmit={form.handleSubmit(() => {})}>
      <FormErrorSummary
        errors={form.formState.errors}
        title="Fix these first"
      />
      <FormField
        control={form.control}
        name="note"
        label="Anything specific?"
        optionalText="(optional)"
      >
        {({ field, control }) => <Textarea {...field} {...control} />}
      </FormField>
      <button type="submit">Save</button>
    </form>
  )
}

describe('FormField', () => {
  it('labels the control and links the error to it', async () => {
    render(<Demo />)
    const box = screen.getByLabelText(/Anything specific\?/)
    expect(box).not.toHaveAttribute('aria-invalid', 'true')

    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    const invalid = await screen.findByLabelText(/Anything specific\?/)
    expect(invalid).toHaveAttribute('aria-invalid', 'true')
    const describedBy = invalid.getAttribute('aria-describedby')
    expect(describedBy).toBeTruthy()
    expect(document.getElementById(describedBy!)).toHaveTextContent(
      'Tell us a little more',
    )
  })

  it('summarises errors with a link to the field', async () => {
    render(<Demo />)
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))
    const summary = await screen.findByText('Fix these first')
    expect(summary.closest('[role="alert"]')).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: 'Tell us a little more' }),
    ).toHaveAttribute('href', '#field-note')
  })
})
