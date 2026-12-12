import { Check } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { cn } from '@/lib/utils'

const chip =
  'absolute rounded-full px-3 py-1 text-xs font-medium whitespace-nowrap'

/** A cluster of tilted chips (decorative) plus a sentence saying what comes next. */
export function ProgressTiles() {
  const { t } = useTranslation()
  return (
    <div className="flex items-center gap-5">
      <div aria-hidden="true" className="relative h-20 w-28 shrink-0">
        <span
          className={cn(
            chip,
            'top-0 left-0 -rotate-6 border border-line-strong bg-ink-deep text-white',
          )}
        >
          {t('signUp.progress.chips.service')}
        </span>
        <span
          className={cn(
            chip,
            'top-6 left-9 z-10 inline-flex rotate-3 items-center gap-1 bg-marigold text-ink',
          )}
        >
          <Check className="size-3" />
          {t('signUp.progress.chips.mood')}
        </span>
        <span
          className={cn(
            chip,
            'top-12 left-1 -rotate-3 border border-line-strong bg-ink-deep text-white',
          )}
        >
          {t('signUp.progress.chips.rating')}
        </span>
      </div>
      <p className="text-sm font-semibold text-white">
        {t('signUp.progress.text')}
      </p>
    </div>
  )
}
