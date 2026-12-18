import { createFileRoute } from '@tanstack/react-router'
import { SignedInLayout } from '@/components/signed-in-layout'
import { requireSignedIn } from '@/lib/auth/guards'

// Pathless layout: every page that needs a signed-in person. It adds no segment to the URL.
export const Route = createFileRoute('/_app')({
  beforeLoad: ({ location }) => requireSignedIn({ location }),
  component: SignedInLayout,
})
