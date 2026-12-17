import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { RemovableChip } from './removable-chip'

describe('RemovableChip', () => {
  it('shows its text and a remove button named for it', () => {
    render(
      <RemovableChip removeLabel="Remove Dark" onRemove={() => {}}>
        Dark
      </RemovableChip>,
    )
    expect(screen.getByText('Dark')).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: 'Remove Dark' }),
    ).toBeInTheDocument()
  })

  it('calls onRemove from the button, by mouse or keyboard', async () => {
    const user = userEvent.setup()
    const onRemove = vi.fn()
    render(
      <RemovableChip removeLabel="Remove Dark" onRemove={onRemove}>
        Dark
      </RemovableChip>,
    )

    await user.click(screen.getByRole('button', { name: 'Remove Dark' }))
    await user.keyboard('{Enter}')

    expect(onRemove).toHaveBeenCalledTimes(2)
  })

  it('cannot be removed while disabled', () => {
    render(
      <RemovableChip removeLabel="Remove Dark" onRemove={() => {}} disabled>
        Dark
      </RemovableChip>,
    )
    expect(screen.getByRole('button', { name: 'Remove Dark' })).toBeDisabled()
  })
})
