import { useTranslation } from 'react-i18next'
import { Card, CardContent } from '@/components/card'
import { Separator } from '@/components/separator'
import type { SignUpValues } from '../schemas'
import { SignUpForm } from './sign-up-form'
import { SocialButtons, type SocialProvider } from './social-buttons'

type AccountCardProps = {
  onSubmit: (values: SignUpValues) => void
  onSocial: (provider: SocialProvider) => void
  isPending?: boolean
  error?: string
}

/** The sign-up card: social buttons, a divider, then the email form. */
export function AccountCard({
  onSubmit,
  onSocial,
  isPending,
  error,
}: AccountCardProps) {
  const { t } = useTranslation()
  return (
    <Card>
      <CardContent className="flex flex-col gap-6">
        <SocialButtons onSelect={onSocial} disabled={isPending} />
        <Separator>{t('signUp.social.divider')}</Separator>
        <SignUpForm onSubmit={onSubmit} isPending={isPending} error={error} />
      </CardContent>
    </Card>
  )
}
