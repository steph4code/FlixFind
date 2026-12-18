import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryClientProvider } from '@tanstack/react-query'
import { createRouter, RouterProvider } from '@tanstack/react-router'
import './index.css'
import './lib/i18n'
import { configureAuth } from './lib/auth/config'
import { installSessionExpiry } from './lib/auth/session-expiry'
import { queryClient } from './lib/query-client'
import { routeTree } from './routeTree.gen'

configureAuth()

const router = createRouter({ routeTree, scrollRestoration: true })

installSessionExpiry(router, queryClient)

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  </StrictMode>,
)
