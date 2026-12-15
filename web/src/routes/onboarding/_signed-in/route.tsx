import { createFileRoute } from '@tanstack/react-router'
import {
  OnboardingLayout,
  requireOnboardingSession,
} from '@/features/onboarding'

// Pathless layout: every step after the account step. It adds no segment to the URL.
export const Route = createFileRoute('/onboarding/_signed-in')({
  beforeLoad: requireOnboardingSession,
  component: OnboardingLayout,
})
