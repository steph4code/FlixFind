import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import * as Sentry from '@sentry/react'
import { LoadError } from '@/components/load-error'

type AppErrorProps = {
  error: unknown
  /** Tries to render again. */
  reset: () => void
}

/**
 * Full-page fallback for an unexpected render error. Reports the error to Sentry (a no-op when Sentry has no DSN)
 * and offers a retry. Used as the router's default error component and the Sentry error boundary's fallback.
 */
export function AppError({ error, reset }: AppErrorProps) {
  const { t } = useTranslation()
  useEffect(() => {
    Sentry.captureException(error)
  }, [error])
  return (
    <main className="mx-auto max-w-xl px-4 py-16">
      <LoadError message={t('common.unexpectedError')} onRetry={reset} />
    </main>
  )
}
