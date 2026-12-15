import { Outlet } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { useSaveDraft } from '../hooks/use-save-draft'

/** Wraps every onboarding step after the account step. Saves the draft to the account, and offers a retry if that fails. */
export function OnboardingLayout() {
  const { t } = useTranslation()
  const { isPending, isError, retry } = useSaveDraft()

  return (
    <>
      {isError && (
        <div
          role="alert"
          className="mx-auto flex max-w-6xl flex-wrap items-center gap-3 px-6 pt-6"
        >
          <div className="flex flex-col">
            <p className="font-bold text-error-text">
              {t('onboarding.save.errorTitle')}
            </p>
            <p className="text-haze">{t('onboarding.save.errorBody')}</p>
          </div>
          <Button
            type="button"
            variant="secondary"
            disabled={isPending}
            onClick={() => void retry()}
          >
            {t('onboarding.save.retry')}
          </Button>
        </div>
      )}
      <Outlet />
    </>
  )
}
