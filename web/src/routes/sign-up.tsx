import { createFileRoute, redirect } from '@tanstack/react-router'

// The account step moved to /onboarding/account. Keep the old address working for existing links.
export const Route = createFileRoute('/sign-up')({
  beforeLoad: () => {
    throw redirect({ to: '/onboarding/account', replace: true })
  },
})
