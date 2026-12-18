import { useState } from 'react'
import { useNavigate } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { Input } from '@/components/input'
import { Label } from '@/components/label'
import { useCurrentUser, useSignOut } from '@/lib/auth/use-current-user'
import { ChangePasswordDialog } from './change-password-dialog'
import { DeleteAccountDialog } from './delete-account-dialog'
import { SettingsSection } from './settings-section'

/** Who is signed in, and the account actions: change password, sign out and delete the account. */
export function AccountSection() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { data: user } = useCurrentUser()
  const signOut = useSignOut()
  const [changed, setChanged] = useState(false)

  return (
    <SettingsSection id="account" title={t('settings.account.title')}>
      <div className="flex max-w-xl flex-col gap-2">
        <Label htmlFor="account-email">
          {t('settings.account.emailLabel')}
        </Label>
        <Input
          id="account-email"
          type="email"
          readOnly
          value={user?.email ?? ''}
          placeholder={t('settings.account.emailUnknown')}
        />
      </div>

      {user?.signInMethod === 'google' ? (
        <p className="text-haze">{t('settings.account.googleNote')}</p>
      ) : (
        <div>
          <ChangePasswordDialog onChanged={() => setChanged(true)} />
        </div>
      )}
      {/* Always in the page, so a screen reader hears the text when it appears. */}
      <p role="status" className="text-sm text-haze">
        {changed ? t('settings.account.passwordChanged') : null}
      </p>

      <div className="flex flex-wrap gap-3">
        <Button
          variant="secondary"
          disabled={signOut.isPending}
          onClick={() =>
            signOut.mutate(undefined, {
              onSuccess: () => void navigate({ to: '/' }),
            })
          }
        >
          {t('settings.account.signOut')}
        </Button>
        <DeleteAccountDialog />
      </div>
    </SettingsSection>
  )
}
