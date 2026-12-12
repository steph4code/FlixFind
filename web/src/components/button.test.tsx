import { render, screen } from '@testing-library/react'
import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
} from '@tanstack/react-router'
import { describe, expect, it } from 'vitest'
import { Button } from '@/components/button'
import { Link } from '@/components/link'

describe('Button', () => {
  it('renders a real button with the cta size classes', () => {
    render(
      <Button size="cta" fullWidth>
        Save list
      </Button>,
    )
    const button = screen.getByRole('button', { name: 'Save list' })
    expect(button).toHaveClass('h-cta', 'rounded-full', 'bg-marigold', 'w-full')
  })

  it('has a light variant for third-party sign-in buttons', () => {
    render(<Button variant="light">Continue with Google</Button>)
    expect(
      screen.getByRole('button', { name: 'Continue with Google' }),
    ).toHaveClass('bg-white', 'text-ink')
  })
})

describe('Link', () => {
  it('renders an anchor that can look like a button', async () => {
    const root = createRootRoute({
      component: () => (
        <Link to="/" appearance="button" size="header">
          Get my picks
        </Link>
      ),
    })
    const index = createRoute({ getParentRoute: () => root, path: '/' })
    const router = createRouter({
      routeTree: root.addChildren([index]),
      history: createMemoryHistory({ initialEntries: ['/'] }),
    })

    render(<RouterProvider router={router} />)
    const link = await screen.findByRole('link', { name: 'Get my picks' })
    expect(link).toHaveAttribute('href', '/')
    expect(link).toHaveClass('bg-marigold', 'rounded-full')
  })
})
