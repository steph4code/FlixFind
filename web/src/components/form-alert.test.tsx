import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { FormAlert } from '@/components/form-alert'

describe('FormAlert', () => {
  it('announces its message as an alert', () => {
    render(<FormAlert>That code isn't right.</FormAlert>)
    expect(screen.getByRole('alert')).toHaveTextContent(
      "That code isn't right.",
    )
  })
})
