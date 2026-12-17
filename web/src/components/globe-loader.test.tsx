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

  it('turns the arc, and stands still when motion is reduced', () => {
    render(<GlobeLoader />)
    const orbit = screen.getByTestId('globe-orbit')
    expect(orbit).toHaveClass('animate-globe-orbit')
    expect(orbit).toHaveClass('motion-reduce:animate-none')
  })

  it('takes a size from className', () => {
    const { container } = render(<GlobeLoader className="size-72" />)
    expect(container.querySelector('svg')).toHaveClass('size-72')
  })
})
