import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { describe, expect, it } from 'vitest'
import { TextareaField } from '@/components/textarea-field'

const schema = z.object({ notes: z.string().min(3, 'Say a bit more') })
type Values = z.infer<typeof schema>

function Demo() {
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { notes: '' },
  })
  return (
    <form noValidate onSubmit={form.handleSubmit(() => {})}>
      <TextareaField
        control={form.control}
        name="notes"
        label="Notes"
        optionalText="(optional)"
        maxLength={20}
      />
      <button type="submit">Save</button>
    </form>
  )
}

describe('TextareaField', () => {
  it('labels the textarea and passes extra props through', () => {
    render(<Demo />)
    const box = screen.getByLabelText(/Notes/)
    expect(box).toHaveAttribute('maxlength', '20')
    expect(screen.getByText('(optional)')).toBeInTheDocument()
  })

  it('marks it invalid and links the error', async () => {
    render(<Demo />)
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))
    const box = await screen.findByLabelText(/Notes/)
    expect(box).toHaveAttribute('aria-invalid', 'true')
    expect(box).toHaveAccessibleDescription('Say a bit more')
  })
})
