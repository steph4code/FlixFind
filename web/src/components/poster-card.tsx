import { ImageOff } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardTitle } from '@/components/card'
import { cn } from '@/lib/utils'

// The full class names are written out so Tailwind can see them at build time.
// Building a class name from a variable (`from-${name}`) would be left out of the CSS.
const gradients = {
  indigo: 'bg-linear-to-b from-poster-indigo to-poster-indigo-deep',
  forest: 'bg-linear-to-b from-poster-forest to-poster-forest-deep',
} as const

export type PosterGradient = keyof typeof gradients

type PosterCardProps = {
  title: string
  /** Gradient used as the background, or as the fallback while an image loads. */
  gradient?: PosterGradient
  /**
   * Optional poster image. When set, the card shows only the poster, because
   * the artwork already carries the title. Without it, a "no poster" placeholder
   * with the title is shown on the gradient instead.
   */
  imageUrl?: string
  className?: string
}

export function PosterCard({
  title,
  gradient = 'indigo',
  imageUrl,
  className,
}: PosterCardProps) {
  const { t } = useTranslation()

  return (
    <Card
      className={cn(
        'relative aspect-2/3 items-center justify-center gap-2 overflow-hidden rounded-poster border-0 p-3 text-center',
        gradients[gradient],
        className,
      )}
    >
      {imageUrl ? (
        <img
          src={imageUrl}
          alt={title}
          className="absolute inset-0 size-full object-cover"
        />
      ) : (
        <>
          <ImageOff aria-hidden="true" className="size-8 text-haze" />
          <CardTitle className="text-xl leading-tight">{title}</CardTitle>
          <p className="text-xs text-haze">{t('posterCard.noPoster')}</p>
        </>
      )}
    </Card>
  )
}
