import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { PicksLoading } from './picks-loading'

describe('PicksLoading', () => {
  it('announces that it is finding picks, with a heading', () => {
    render(<PicksLoading moodLabels={[]} />)
    expect(screen.getByRole('status')).toHaveTextContent('Finding your picks')
    expect(
      screen.getByRole('heading', {
        level: 1,
        name: 'Finding your recommendations...',
      }),
    ).toBeInTheDocument()
  })

  it('names one mood', () => {
    render(<PicksLoading moodLabels={['Cozy']} />)
    expect(
      screen.getByText('Checking cozy shows, and where they stream for you.'),
    ).toBeInTheDocument()
  })

  it('joins two moods with "and"', () => {
    render(<PicksLoading moodLabels={['Cozy', 'Mind-bending']} />)
    expect(
      screen.getByText(
        'Checking cozy and mind-bending shows, and where they stream for you.',
      ),
    ).toBeInTheDocument()
  })

  it('joins three moods as a list', () => {
    render(<PicksLoading moodLabels={['Cozy', 'Dark', 'Funny']} />)
    expect(
      screen.getByText(
        'Checking cozy, dark, and funny shows, and where they stream for you.',
      ),
    ).toBeInTheDocument()
  })

  it('uses a generic line when there are no moods', () => {
    render(<PicksLoading moodLabels={[]} />)
    expect(
      screen.getByText(
        'Checking shows and films from around the world, and where they stream for you.',
      ),
    ).toBeInTheDocument()
  })

  it('shows no count', () => {
    render(<PicksLoading moodLabels={['Cozy']} />)
    expect(screen.queryByText(/found/i)).not.toBeInTheDocument()
  })
})
