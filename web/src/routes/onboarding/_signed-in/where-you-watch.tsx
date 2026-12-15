import { createFileRoute } from '@tanstack/react-router'
import { WhereYouWatchPage } from '@/features/onboarding'

export const Route = createFileRoute('/onboarding/_signed-in/where-you-watch')({
  component: WhereYouWatchPage,
})
