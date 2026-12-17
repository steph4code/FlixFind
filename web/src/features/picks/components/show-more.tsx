import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'

type ShowMoreProps = {
  onShowMore: () => void
  /** True while the next ten are being found. */
  isLoading: boolean
}

/** "Want 10 more?" with the button that reveals the next ten. */
export function ShowMore({ onShowMore, isLoading }: ShowMoreProps) {
  const { t } = useTranslation()
  return (
    <section className="flex flex-col gap-4 rounded-card border border-line bg-ink-deep p-6 sm:flex-row sm:items-center sm:justify-between sm:px-8">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white">
          {t('picks.more.title')}
        </h2>
        <p className="text-haze">{t('picks.more.body')}</p>
      </div>
      <Button
        type="button"
        size="cta"
        disabled={isLoading}
        onClick={onShowMore}
      >
        {isLoading ? t('picks.more.loading') : t('picks.more.button')}
      </Button>
    </section>
  )
}
