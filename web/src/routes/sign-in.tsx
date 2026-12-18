import { createFileRoute } from '@tanstack/react-router'
import { SignInPage } from '@/features/auth'

// `redirect` is where the guard (or an expired session) was taking the person. The page checks it before use.
export const Route = createFileRoute('/sign-in')({
  validateSearch: (search: Record<string, unknown>): { redirect?: string } =>
    typeof search.redirect === 'string' ? { redirect: search.redirect } : {},
  component: SignInPage,
})
