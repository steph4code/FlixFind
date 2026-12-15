import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { Card, CardContent } from '@/components/card'

type SignedInCardProps = {
  /** Their email, or undefined when the sign-in provider didn't share one. */
  email?: string
  onContinue: () => void
  onSwitchAccount: () => void
  isSwitching?: boolean
}

/** Shown in place of the sign-up form when someone reaches the account step already signed in. */
export function SignedInCard({
  email,
  onContinue,
  onSwitchAccount,
  isSwitching,
}: SignedInCardProps) {
  const { t } = useTranslation()
  return (
    <Card>
      <CardContent className="flex flex-col gap-6">
        <div className="flex flex-col gap-2">
          <h2 className="text-2xl font-extrabold text-white">
            {t('signUp.signedIn.title')}
          </h2>
          <p className="text-haze">
            {email
              ? t('signUp.signedIn.as', { email })
              : t('signUp.signedIn.asUnknown')}
          </p>
        </div>
        <div className="flex flex-col gap-3">
          <Button fullWidth onClick={onContinue}>
            {t('signUp.signedIn.continue')}
          </Button>
          <Button
            variant="secondary"
            fullWidth
            disabled={isSwitching}
            onClick={onSwitchAccount}
          >
            {t('signUp.signedIn.switch')}
          </Button>
        </div>
      </CardContent>
    </Card>
  )
}
