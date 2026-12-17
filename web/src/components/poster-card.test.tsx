import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { PosterCard } from '@/components/poster-card'

describe('PosterCard', () => {
  it('shows the title and a no-poster note on the chosen gradient without an image', () => {
    const { container } = render(<PosterCard title="Dark" gradient="forest" />)
    expect(screen.getByText('Dark')).toBeInTheDocument()
    expect(screen.getByText('No poster available')).toBeInTheDocument()
    expect(container.firstChild).toHaveClass('from-poster-forest')
    expect(screen.queryByRole('img')).toBeNull()
  })

  it('shows only the poster, named by its alt text, when imageUrl is given', () => {
    const { container } = render(
      <PosterCard title="Dark" imageUrl="/dark.jpg" className="w-32" />,
    )
    const image = screen.getByRole('img', { name: 'Dark' })
    expect(image).toHaveAttribute('src', '/dark.jpg')
    expect(screen.queryByText('Dark')).toBeNull()
    expect(screen.queryByText('No poster available')).toBeNull()
    expect(container.firstChild).toHaveClass('w-32')
  })

  it('keeps the page language in sync with i18n', () => {
    expect(document.documentElement.lang).toBe('en')
  })

  it('shows a tag in the corner', () => {
    render(<PosterCard title="Dark" tag="Germany" />)
    expect(screen.getByText('Germany')).toBeInTheDocument()
  })

  it('fades when dimmed', () => {
    const { container } = render(<PosterCard title="Dark" dimmed />)
    expect(container.firstChild).toHaveClass('opacity-50')
  })
})
