import { createFileRoute } from '@tanstack/react-router'
import { WhereYouWatchPage } from '@/features/onboarding'

export const Route = createFileRoute('/onboarding/where-you-watch')({
  component: WhereYouWatchPage,
})
