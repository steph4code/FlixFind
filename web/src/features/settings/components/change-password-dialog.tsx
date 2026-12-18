import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogFooter,
  DialogTrigger,
} from '@/components/dialog'
import { FormErrorSummary } from '@/components/field'
import { FormAlert } from '@/components/form-alert'
import { InputField } from '@/components/input-field'
import { authErrorKey } from '@/lib/auth/errors'
import { useTranslatedResolver } from '@/lib/forms/use-translated-resolver'
import { useChangePassword } from '../api/mutations'
import { changePasswordSchema, type ChangePasswordValues } from '../schemas'

// Cognito says NotAuthorizedException when the current password is wrong.
const WRONG_CURRENT = {
  NotAuthorizedException: 'settings.password.errors.wrongCurrent',
}

type FormProps = { onChanged: () => void }

function ChangePasswordForm({ onChanged }: FormProps) {
  const { t } = useTranslation()
  const resolver =
    useTranslatedResolver<ChangePasswordValues>(changePasswordSchema)
  const form = useForm<ChangePasswordValues>({
    resolver,
    defaultValues: {
      currentPassword: '',
      newPassword: '',
      confirmPassword: '',
    },
  })
  const mutation = useChangePassword()
  const [alert, setAlert] = useState<string>()

  function onSubmit({ currentPassword, newPassword }: ChangePasswordValues) {
    setAlert(undefined)
    mutation.mutate(
      { currentPassword, newPassword },
      {
        onSuccess: onChanged,
        onError: (error) => {
          const key = authErrorKey(error, WRONG_CURRENT)
          const message = t(key)
          // Put the message on the field it is about, so it is linked and listed in the summary.
          if (key === WRONG_CURRENT.NotAuthorizedException) {
            form.setError('currentPassword', { type: 'server', message })
          } else if (
            error instanceof Error &&
            error.name === 'InvalidPasswordException'
          ) {
            form.setError('newPassword', { type: 'server', message })
          } else {
            setAlert(message)
          }
        },
      },
    )
  }

  return (
    <form
      noValidate
      className="flex flex-col gap-5"
      onSubmit={form.handleSubmit(onSubmit)}
    >
      <InputField
        control={form.control}
        name="currentPassword"
        label={t('settings.password.current')}
        type="password"
        autoComplete="current-password"
      />
      <InputField
        control={form.control}
        name="newPassword"
        label={t('settings.password.new')}
        description={t('settings.password.newHint')}
        type="password"
        autoComplete="new-password"
      />
      <InputField
        control={form.control}
        name="confirmPassword"
        label={t('settings.password.confirm')}
        type="password"
        autoComplete="new-password"
      />

      <FormErrorSummary
        errors={form.formState.errors}
        title={t('settings.password.errorSummaryTitle')}
      />
      {alert ? <FormAlert>{alert}</FormAlert> : null}

      <DialogFooter>
        <DialogClose asChild>
          <Button type="button" variant="secondary">
            {t('settings.password.cancel')}
          </Button>
        </DialogClose>
        <Button type="submit" disabled={mutation.isPending}>
          {mutation.isPending
            ? t('settings.password.pending')
            : t('settings.password.submit')}
        </Button>
      </DialogFooter>
    </form>
  )
}

type ChangePasswordDialogProps = {
  /** Called after the password changed and the dialog closed. */
  onChanged: () => void
}

/** The "Change password" button and the dialog it opens. Closing returns focus to the button. */
export function ChangePasswordDialog({ onChanged }: ChangePasswordDialogProps) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button variant="secondary">
          {t('settings.account.changePassword')}
        </Button>
      </DialogTrigger>
      <DialogContent
        title={t('settings.password.title')}
        description={t('settings.password.description')}
      >
        <ChangePasswordForm
          onChanged={() => {
            setOpen(false)
            onChanged()
          }}
        />
      </DialogContent>
    </Dialog>
  )
}
