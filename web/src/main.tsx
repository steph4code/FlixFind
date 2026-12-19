import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import * as Sentry from '@sentry/react'
import { QueryClientProvider } from '@tanstack/react-query'
import { createRouter, RouterProvider } from '@tanstack/react-router'
import './index.css'
import './lib/i18n'
import { configureAuth } from './lib/auth/config'
import { installSessionExpiry } from './lib/auth/session-expiry'
import { AppError } from './components/app-error'
import { queryClient } from './lib/query-client'
import { routeTree } from './routeTree.gen'

if (import.meta.env.VITE_SENTRY_DSN) {
  Sentry.init({
    dsn: import.meta.env.VITE_SENTRY_DSN,
    environment: import.meta.env.MODE,
    // No emails, names, tokens or search text: Sentry v11 collects these by default, so switch each off.
    dataCollection: {
      userInfo: false,
      cookies: false,
      httpHeaders: false,
      httpBodies: [],
      urlQueryParams: false,
    },
    tracesSampleRate: 0, // errors only
  })
}

configureAuth()

const router = createRouter({
  routeTree,
  scrollRestoration: true,
  // Router catches errors thrown while rendering a route, so a parent error boundary never sees them.
  defaultErrorComponent: ({ error, reset }) => (
    <AppError error={error} reset={reset} />
  ),
})

installSessionExpiry(router, queryClient)

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <Sentry.ErrorBoundary
      fallback={({ error, resetError }) => (
        <AppError error={error} reset={resetError} />
      )}
    >
      <QueryClientProvider client={queryClient}>
        <RouterProvider router={router} />
      </QueryClientProvider>
    </Sentry.ErrorBoundary>
  </StrictMode>,
)
