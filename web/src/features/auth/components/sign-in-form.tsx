import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { FormErrorSummary } from '@/components/field'
import { FormAlert } from '@/components/form-alert'
import { InputField } from '@/components/input-field'
import { useTranslatedResolver } from '@/lib/forms/use-translated-resolver'
import { signInSchema, type SignInValues } from '../schemas'

type SignInFormProps = {
  onSubmit: (values: SignInValues) => void
  isPending?: boolean
  /** Already translated message, for example "That email and password don't match." */
  error?: string
}

export function SignInForm({ onSubmit, isPending, error }: SignInFormProps) {
  const { t } = useTranslation()
  const resolver = useTranslatedResolver<SignInValues>(signInSchema)
  const form = useForm<SignInValues>({
    resolver,
    defaultValues: { email: '', password: '' },
  })

  return (
    <form
      noValidate
      className="flex flex-col gap-5"
      onSubmit={form.handleSubmit(onSubmit)}
    >
      <InputField
        control={form.control}
        name="email"
        label={t('signIn.form.email')}
        type="email"
        autoComplete="email"
        placeholder={t('signIn.form.emailPlaceholder')}
      />

      <InputField
        control={form.control}
        name="password"
        label={t('signIn.form.password')}
        type="password"
        autoComplete="current-password"
      />

      <FormErrorSummary
        errors={form.formState.errors}
        title={t('signIn.form.errorSummaryTitle')}
      />

      {error ? <FormAlert>{error}</FormAlert> : null}

      <Button type="submit" size="cta" fullWidth disabled={isPending}>
        {isPending ? t('signIn.form.pending') : t('signIn.form.submit')}
      </Button>
    </form>
  )
}
