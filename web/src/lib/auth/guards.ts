import { redirect } from '@tanstack/react-router'
import { getAccessToken } from './token'

/**
 * Route guard for pages that need a signed-in person. Anyone without a session goes to the sign-in page,
 * which sends them back to where they were headed.
 */
export async function requireSignedIn(context?: {
  location: { href: string }
}) {
  if (!(await getAccessToken())) {
    throw redirect({
      to: '/sign-in',
      search: context ? { redirect: context.location.href } : undefined,
      replace: true,
    })
  }
}
