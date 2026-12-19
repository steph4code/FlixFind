import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { GoogleIcon } from '@/components/google-icon'
import { SOCIAL_PROVIDERS, type SocialProvider } from '@/lib/auth/social'

export type { SocialProvider }

const PROVIDER_ICONS = { google: GoogleIcon } satisfies Record<
  SocialProvider,
  typeof GoogleIcon
>

type SocialButtonsProps = {
  onSelect: (provider: SocialProvider) => void
  disabled?: boolean
}

export function SocialButtons({ onSelect, disabled }: SocialButtonsProps) {
  const { t } = useTranslation()
  return (
    <div className="flex flex-col gap-3">
      {SOCIAL_PROVIDERS.map((provider) => {
        const Icon = PROVIDER_ICONS[provider]
        return (
          <Button
            key={provider}
            type="button"
            variant="light"
            fullWidth
            disabled={disabled}
            onClick={() => onSelect(provider)}
          >
            <Icon />
            {t(`signUp.social.${provider}`)}
          </Button>
        )
      })}
    </div>
  )
}
