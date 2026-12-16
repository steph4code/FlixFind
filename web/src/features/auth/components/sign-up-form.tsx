import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { FormErrorSummary } from '@/components/field'
import { FormAlert } from '@/components/form-alert'
import { InputField } from '@/components/input-field'
import { useTranslatedResolver } from '@/lib/forms/use-translated-resolver'
import { signUpSchema, type SignUpValues } from '../schemas'

type SignUpFormProps = {
  onSubmit: (values: SignUpValues) => void
  isPending?: boolean
  /** Already translated message from the server, for example "That email is already registered." */
  error?: string
}

export function SignUpForm({ onSubmit, isPending, error }: SignUpFormProps) {
  const { t } = useTranslation()
  const resolver = useTranslatedResolver<SignUpValues>(signUpSchema)
  const form = useForm<SignUpValues>({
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
        label={t('signUp.form.email')}
        type="email"
        autoComplete="email"
        placeholder={t('signUp.form.emailPlaceholder')}
      />

      <InputField
        control={form.control}
        name="password"
        label={t('signUp.form.password')}
        description={t('signUp.form.passwordHint')}
        type="password"
        autoComplete="new-password"
      />

      <FormErrorSummary
        errors={form.formState.errors}
        title={t('signUp.form.errorSummaryTitle')}
      />

      {error ? <FormAlert>{error}</FormAlert> : null}

      <Button type="submit" size="cta" fullWidth disabled={isPending}>
        {isPending ? t('signUp.form.pending') : t('signUp.form.submit')}
      </Button>
    </form>
  )
}
