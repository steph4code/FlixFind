import { Globe, Play } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from '@/components/link'
import { cn } from '@/lib/utils'

type LogoProps = {
  className?: string
}

/** FlixFind mark and wordmark. Links to the homepage. */
export function Logo({ className }: LogoProps) {
  const { t } = useTranslation()
  return (
    <Link
      to="/"
      aria-label={t('brand.homeLink')}
      className={cn(
        'inline-flex min-h-touch items-center gap-2 text-lg font-bold text-white hover:text-white hover:no-underline',
        className,
      )}
    >
      <span aria-hidden="true" className="relative inline-flex">
        <Globe className="size-7" />
        {/* Play button in the middle of the globe. */}
        <Play className="absolute inset-0 m-auto size-3 fill-marigold text-marigold" />
      </span>
      {t('brand.name')}
    </Link>
  )
}
