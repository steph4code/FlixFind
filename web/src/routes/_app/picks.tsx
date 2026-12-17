import { createFileRoute } from '@tanstack/react-router'
import { requireOnboardingSession } from '@/features/onboarding'
import { PicksPage } from '@/features/picks'

export const Route = createFileRoute('/_app/picks')({
  beforeLoad: requireOnboardingSession,
  component: PicksPage,
})
