import { render, screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { HowItWorks } from './how-it-works'

describe('HowItWorks', () => {
  it('lists the three steps in order, under a heading the header link can reach', () => {
    render(<HowItWorks />)

    const section = screen.getByRole('region', { name: 'How it works' })
    expect(section).toHaveAttribute('id', 'how-it-works')
    const steps = within(section).getAllByRole('listitem')
    expect(steps).toHaveLength(3)
    expect(steps[0]).toHaveTextContent('01')
    expect(steps[0]).toHaveTextContent("Tell us what you're after")
    expect(steps[2]).toHaveTextContent('Get picks that fit')
  })
})
