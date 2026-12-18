import { createFileRoute } from '@tanstack/react-router'
import { FindPicksPage } from '@/features/home'

export const Route = createFileRoute('/_app/find')({
  component: FindPicksPage,
})
