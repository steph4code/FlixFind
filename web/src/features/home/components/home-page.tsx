import { useCurrentUser } from '@/lib/auth/use-current-user'
import { HomePage as SignedOutHome } from '../../onboarding'
import { SignedInHome } from './signed-in-home'

/** The page at "/": the home for someone signed in, or the sign-up funnel for a visitor. */
export function HomePage() {
  const { data: user, isPending } = useCurrentUser()
  // The session is read from the device, so this is brief; showing the funnel first would flash it at signed-in people.
  if (isPending) return null
  return user ? <SignedInHome /> : <SignedOutHome />
}
