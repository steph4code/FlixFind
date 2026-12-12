import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { Separator } from '@/components/separator'

describe('Separator', () => {
  it('shows the label text and hides the lines from screen readers', () => {
    const { container } = render(<Separator>or use your email</Separator>)
    expect(screen.getByText('or use your email')).toBeVisible()
    expect(container.querySelectorAll('[role="separator"]')).toHaveLength(0)
  })

  it('renders a plain decorative line without a label', () => {
    const { container } = render(<Separator />)
    expect(container.querySelector('[data-slot="separator"]')).toBeTruthy()
  })
})
