import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { FormErrorSummary } from '@/components/field'
import { FormAlert } from '@/components/form-alert'
import { InputField } from '@/components/input-field'
import { useTranslatedResolver } from '@/lib/forms/use-translated-resolver'
import {
  CONFIRM_CODE_LENGTH,
  confirmCodeSchema,
  type ConfirmCodeValues,
} from '../schemas'

type ConfirmCodeFormProps = {
  /** Where the code was sent. */
  email: string
  onSubmit: (values: ConfirmCodeValues) => void
  onResend: () => void
  onChangeEmail: () => void
  isPending?: boolean
  isResending?: boolean
  /** True after a new code was sent. */
  resent?: boolean
  /** Already translated message, for example "That code isn't right." */
  error?: string
}

/** Onboarding step 1, second half: enter the code Cognito emailed. */
export function ConfirmCodeForm({
  email,
  onSubmit,
  onResend,
  onChangeEmail,
  isPending,
  isResending,
  resent,
  error,
}: ConfirmCodeFormProps) {
  const { t } = useTranslation()
  const resolver = useTranslatedResolver<ConfirmCodeValues>(confirmCodeSchema)
  const form = useForm<ConfirmCodeValues>({
    resolver,
    defaultValues: { code: '' },
  })

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-col gap-2">
        <h2 className="text-2xl font-bold text-white">
          {t('signUp.confirm.title')}
        </h2>
        <p className="text-haze">{t('signUp.confirm.intro', { email })}</p>
      </div>

      <form
        noValidate
        className="flex flex-col gap-5"
        onSubmit={form.handleSubmit(onSubmit)}
      >
        <InputField
          control={form.control}
          name="code"
          label={t('signUp.confirm.code')}
          description={t('signUp.confirm.codeHint')}
          inputMode="numeric"
          autoComplete="one-time-code"
          maxLength={CONFIRM_CODE_LENGTH}
        />

        <FormErrorSummary
          errors={form.formState.errors}
          title={t('signUp.form.errorSummaryTitle')}
        />

        {error ? <FormAlert>{error}</FormAlert> : null}

        <Button type="submit" size="cta" fullWidth disabled={isPending}>
          {isPending ? t('signUp.confirm.pending') : t('signUp.confirm.submit')}
        </Button>
      </form>

      <div className="flex flex-col gap-1">
        <p role="status" className="min-h-5 text-sm text-haze">
          {resent ? t('signUp.confirm.resent') : null}
        </p>
        <div className="flex flex-wrap gap-x-4">
          <Button
            type="button"
            variant="ghost"
            disabled={isResending}
            onClick={onResend}
          >
            {t('signUp.confirm.resend')}
          </Button>
          <Button type="button" variant="ghost" onClick={onChangeEmail}>
            {t('signUp.confirm.changeEmail')}
          </Button>
        </div>
      </div>
    </div>
  )
}
