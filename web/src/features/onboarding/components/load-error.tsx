import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'

type LoadErrorProps = {
  /** What didn't load, already translated. For example "We couldn't load the moods." */
  message: string
  onRetry: () => void
}

/** A message with a retry button, for data that didn't load. */
export function LoadError({ message, onRetry }: LoadErrorProps) {
  const { t } = useTranslation()
  return (
    <div className="flex flex-wrap items-center gap-3">
      <p className="text-sm text-error-text" role="alert">
        {message}
      </p>
      <Button type="button" variant="secondary" onClick={onRetry}>
        {t('common.retry')}
      </Button>
    </div>
  )
}
