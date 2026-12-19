import { Globe, Play } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from '@/components/link'
import { cn } from '@/lib/utils'

type LogoProps = {
  className?: string
  /** `sm` is for the footer sign-off, a step below the header logo. */
  size?: 'md' | 'sm'
}

/** FlixFind mark and wordmark. Links to the homepage. */
export function Logo({ className, size = 'md' }: LogoProps) {
  const { t } = useTranslation()
  return (
    <Link
      to="/"
      aria-label={t('brand.homeLink')}
      className={cn(
        'inline-flex min-h-touch items-center gap-2 font-bold text-white hover:text-white hover:no-underline',
        size === 'sm' ? 'text-base' : 'text-lg',
        className,
      )}
    >
      <span aria-hidden="true" className="relative inline-flex">
        <Globe className={size === 'sm' ? 'size-6' : 'size-7'} />
        {/* Play button in the middle of the globe. */}
        <Play
          className={cn(
            'absolute inset-0 m-auto fill-marigold text-marigold',
            size === 'sm' ? 'size-2.5' : 'size-3',
          )}
        />
      </span>
      {t('brand.name')}
    </Link>
  )
}
