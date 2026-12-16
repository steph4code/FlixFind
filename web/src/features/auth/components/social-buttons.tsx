import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { SOCIAL_PROVIDERS, type SocialProvider } from '@/lib/auth/social'

export type { SocialProvider }

type SocialButtonsProps = {
  onSelect: (provider: SocialProvider) => void
  disabled?: boolean
}

export function SocialButtons({ onSelect, disabled }: SocialButtonsProps) {
  const { t } = useTranslation()
  return (
    <div className="flex flex-col gap-3">
      {SOCIAL_PROVIDERS.map((provider) => (
        <Button
          key={provider}
          type="button"
          variant="light"
          fullWidth
          disabled={disabled}
          onClick={() => onSelect(provider)}
        >
          {t(`signUp.social.${provider}`)}
        </Button>
      ))}
    </div>
  )
}
