import { createFileRoute } from '@tanstack/react-router'
import { TastePage } from '@/features/onboarding'

export const Route = createFileRoute('/onboarding/_signed-in/taste')({
  component: TastePage,
})
