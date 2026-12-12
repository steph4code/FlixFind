import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'

const SOCIAL_PROVIDERS = ['google', 'apple'] as const
export type SocialProvider = (typeof SOCIAL_PROVIDERS)[number]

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
