import { Search } from 'lucide-react'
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

  it('renders no wrapper or icon without leadingIcon', () => {
    const { container } = render(<Input aria-label="Email" />)
    expect(container.firstElementChild).toBe(screen.getByRole('textbox'))
    expect(container.querySelector('svg')).toBeNull()
    expect(screen.getByRole('textbox')).not.toHaveClass('pl-12')
  })

  describe('with leadingIcon', () => {
    it('hides the icon from the accessibility tree and pads the text', () => {
      const { container } = render(
        <Input leadingIcon={Search} aria-label="Search" />,
      )
      const icon = container.querySelector('svg')
      expect(icon).toHaveAttribute('aria-hidden', 'true')
      expect(icon).toHaveClass('pointer-events-none')
      expect(screen.queryByRole('img')).toBeNull()
      expect(screen.getByRole('textbox')).toHaveClass('pl-12')
    })

    it('is still named by a real label', () => {
      render(
        <>
          <label htmlFor="q">Find a service</label>
          <Input id="q" leadingIcon={Search} />
        </>,
      )
      expect(
        screen.getByRole('textbox', { name: 'Find a service' }),
      ).toBeInTheDocument()
    })

    it('passes className to the input so it can be a pill', () => {
      render(
        <Input
          leadingIcon={Search}
          aria-label="Search"
          className="rounded-full"
        />,
      )
      expect(screen.getByRole('textbox')).toHaveClass('rounded-full')
    })
  })
})
