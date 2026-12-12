import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { Badge } from './badge'

describe('Badge', () => {
  it('renders its text as a plain, non-interactive element', () => {
    render(<Badge>Cozy</Badge>)
    expect(screen.getByText('Cozy')).toBeInTheDocument()
    expect(screen.queryByRole('button')).not.toBeInTheDocument()
  })

  it('merges a custom class', () => {
    render(<Badge className="mt-2">Cozy</Badge>)
    expect(screen.getByText('Cozy')).toHaveClass('mt-2')
  })
})
