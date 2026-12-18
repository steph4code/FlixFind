import { Check } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { latestStatus, useSaveStatusStore, type SaveStatus } from '../store'

type SaveStatusProps = {
  status: SaveStatus
  onRetry: () => void
}

/**
 * Says whether the latest change is saved. A polite live region, so a screen reader hears
 * "Saving…", "Saved" or the error without losing its place. Idle shows the standing note.
 */
export function SaveStatus({ status, onRetry }: SaveStatusProps) {
  const { t } = useTranslation()
  return (
    <div
      role="status"
      aria-live="polite"
      className="flex flex-wrap items-center gap-x-3 text-sm text-haze"
    >
      {status === 'error' ? (
        <>
          <span className="text-error-text">{t('settings.status.error')}</span>
          <Button type="button" variant="secondary" onClick={onRetry}>
            {t('settings.status.retry')}
          </Button>
        </>
      ) : (
        <span className="inline-flex items-center gap-2">
          <Check aria-hidden="true" className="size-4 text-marigold" />
          {status === 'saving'
            ? t('settings.status.saving')
            : status === 'saved'
              ? t('settings.status.saved')
              : t('settings.autosaveNote')}
        </span>
      )}
    </div>
  )
}

/** The page's status: the latest of every section's saves. */
export function PageSaveStatus() {
  const sections = useSaveStatusStore((state) => state.sections)
  const { status, retry } = latestStatus(sections)
  return <SaveStatus status={status} onRetry={retry} />
}

type SaveErrorProps = {
  id: string
  status: SaveStatus
  onRetry: () => void
}

/**
 * The failure, next to the control that failed. It is not a live region (the page status already
 * announces it); a control points at it with `aria-describedby={id}`.
 */
export function SaveError({ id, status, onRetry }: SaveErrorProps) {
  const { t } = useTranslation()
  if (status !== 'error') return null
  return (
    <div id={id} className="flex flex-wrap items-center gap-3">
      <p className="text-sm text-error-text">{t('settings.status.error')}</p>
      <Button type="button" variant="secondary" onClick={onRetry}>
        {t('settings.status.retry')}
      </Button>
    </div>
  )
}
