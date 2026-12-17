import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { GlobeLoader } from './globe-loader'

describe('GlobeLoader', () => {
  it('is decorative: hidden from screen readers', () => {
    const { container } = render(<GlobeLoader />)
    expect(container.querySelector('svg')).toHaveAttribute(
      'aria-hidden',
      'true',
    )
  })

  it('sweeps two meridians, and stands still when motion is reduced', () => {
    render(<GlobeLoader />)
    const meridians = screen.getAllByTestId('globe-meridian')
    expect(meridians).toHaveLength(2)
    for (const meridian of meridians) {
      expect(meridian).toHaveClass('animate-globe-sweep')
      expect(meridian).toHaveClass('motion-reduce:animate-none')
    }
  })

  it('takes a size from className', () => {
    const { container } = render(<GlobeLoader className="size-72" />)
    expect(container.querySelector('svg')).toHaveClass('size-72')
  })
})
