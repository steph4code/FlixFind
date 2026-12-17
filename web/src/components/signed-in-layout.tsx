import { Outlet } from '@tanstack/react-router'
import { AppHeader } from '@/components/app-header'

/** The frame around every page that needs a signed-in person: the app header, then the page itself. */
export function SignedInLayout() {
  return (
    <>
      <AppHeader />
      <Outlet />
    </>
  )
}
