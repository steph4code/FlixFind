import { createFileRoute } from '@tanstack/react-router'
import { SignUpPage } from '@/features/onboarding'

export const Route = createFileRoute('/onboarding/account')({
  component: SignUpPage,
})
