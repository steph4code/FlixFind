import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { Input } from '@/components/input'

describe('Input', () => {
  it('renders a labelled text box with the FlixFind look', () => {
    render(<Input aria-label="Email" type="email" aria-invalid />)
    const input = screen.getByRole('textbox', { name: 'Email' })
    expect(input).toHaveClass('h-cta', 'rounded-field', 'bg-ink-deep')
    expect(input).toHaveAttribute('aria-invalid', 'true')
  })
})
