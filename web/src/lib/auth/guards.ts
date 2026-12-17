import { redirect } from '@tanstack/react-router'
import { getAccessToken } from './token'

/** Route guard for pages that need a signed-in person. Anyone without a session goes to the sign-in page. */
export async function requireSignedIn() {
  if (!(await getAccessToken())) {
    throw redirect({ to: '/sign-in', replace: true })
  }
}
