import { createFileRoute } from '@tanstack/react-router'
import { HomePage } from '@/features/onboarding'

export const Route = createFileRoute('/')({ component: HomePage })
