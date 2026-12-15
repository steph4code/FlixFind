import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'

/** A message with a retry button, for data that didn't load. */
export function LoadError({ onRetry }: { onRetry: () => void }) {
  const { t } = useTranslation()
  return (
    <div className="flex flex-wrap items-center gap-3">
      <p className="text-sm text-error-text" role="alert">
        {t('onboarding.where.loadError')}
      </p>
      <Button type="button" variant="secondary" onClick={onRetry}>
        {t('onboarding.where.retry')}
      </Button>
    </div>
  )
}
