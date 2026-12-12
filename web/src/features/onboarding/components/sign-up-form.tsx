import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { FormErrorSummary, FormField } from '@/components/field'
import { Input } from '@/components/input'
import { PasswordInput } from '@/components/password-input'
import { useTranslatedResolver } from '../hooks/use-translated-resolver'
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
      <FormField
        control={form.control}
        name="email"
        label={t('signUp.form.email')}
      >
        {({ field, control }) => (
          <Input
            {...field}
            id={control.id}
            type="email"
            autoComplete="email"
            aria-invalid={control['aria-invalid']}
            aria-describedby={control['aria-describedby']}
            placeholder={t('signUp.form.emailPlaceholder')}
          />
        )}
      </FormField>

      <FormField
        control={form.control}
        name="password"
        label={t('signUp.form.password')}
        description={t('signUp.form.passwordHint')}
      >
        {({ field, control }) => (
          <PasswordInput
            {...field}
            id={control.id}
            autoComplete="new-password"
            aria-invalid={control['aria-invalid']}
            aria-describedby={control['aria-describedby']}
          />
        )}
      </FormField>

      <FormErrorSummary
        errors={form.formState.errors}
        title={t('signUp.form.errorSummaryTitle')}
      />

      {error ? (
        <p
          role="alert"
          className="rounded-field border border-error bg-error-panel p-4 text-sm text-error-text"
        >
          {error}
        </p>
      ) : null}

      <Button type="submit" size="cta" fullWidth disabled={isPending}>
        {isPending ? t('signUp.form.pending') : t('signUp.form.submit')}
      </Button>
    </form>
  )
}
