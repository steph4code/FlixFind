import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { SkeletonTiles } from './skeleton-tiles'

describe('SkeletonTiles', () => {
  it('shows 10 tiles, 4 of them filled, hidden from screen readers', () => {
    const { container } = render(<SkeletonTiles />)
    const tiles = screen.getAllByTestId('skeleton-tile')
    expect(tiles).toHaveLength(10)
    expect(
      tiles.filter((tile) => tile.className.includes('bg-marigold')),
    ).toHaveLength(4)
    expect(container.firstChild).toHaveAttribute('aria-hidden', 'true')
  })

  it('loops and stands still when motion is reduced', () => {
    render(<SkeletonTiles />)
    for (const tile of screen.getAllByTestId('skeleton-tile')) {
      expect(tile).toHaveClass(
        'animate-tile-fill',
        'motion-reduce:animate-none',
      )
    }
  })

  it('takes the count and filled number', () => {
    render(<SkeletonTiles count={5} filled={0} />)
    expect(screen.getAllByTestId('skeleton-tile')).toHaveLength(5)
  })
})
