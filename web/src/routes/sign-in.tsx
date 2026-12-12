import { createFileRoute } from '@tanstack/react-router'

// Placeholder so the homepage "Sign in" link has somewhere to go. Real sign-in comes with auth.
export const Route = createFileRoute('/sign-in')({
  component: () => <main className="p-8">Sign in is coming soon.</main>,
})
