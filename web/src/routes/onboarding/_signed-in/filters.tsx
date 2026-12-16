import { createFileRoute } from '@tanstack/react-router'
import { FiltersPage } from '@/features/onboarding'

export const Route = createFileRoute('/onboarding/_signed-in/filters')({
  component: FiltersPage,
})
