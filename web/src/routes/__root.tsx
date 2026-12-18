import { createRootRoute, Outlet } from '@tanstack/react-router'
import { SiteFooter } from '@/components/site-footer'

export const Route = createRootRoute({
  component: () => (
    <>
      <Outlet />
      <SiteFooter />
    </>
  ),
})
