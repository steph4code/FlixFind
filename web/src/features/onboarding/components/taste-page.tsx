import { ChevronLeft } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from '@/components/link'
import { Separator } from '@/components/separator'
import { useReactionCount } from '@/features/reactions'
import { FavoritesPanel, RatingGrid } from '@/features/taste'
import { OnboardingHeader } from './onboarding-header'

/**
 * Onboarding step 4: favorites and ratings. Every answer is saved as it is given, so "Show my picks" and "Skip"
 * only move on. Both are optional.
 */
export function TastePage() {
  const { t } = useTranslation()
  const count = useReactionCount()

  return (
    <>
      <OnboardingHeader currentStep={4} />
      <main className="mx-auto flex max-w-6xl flex-col gap-10 px-6 py-10">
        <div className="flex flex-wrap items-end justify-between gap-6">
          <div className="flex flex-col gap-4">
            <Link
              to="/onboarding/filters"
              className="inline-flex min-h-touch w-fit items-center gap-1 text-haze"
            >
              <ChevronLeft aria-hidden="true" className="size-5" />
              {t('onboarding.taste.back')}
            </Link>
            <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
              {t('onboarding.taste.title')}
            </h1>
            <p className="text-lg text-haze">{t('onboarding.taste.intro')}</p>
          </div>
          <div className="flex w-full flex-col items-center gap-2 sm:w-auto sm:min-w-56">
            <p aria-live="polite" className="text-sm text-haze">
              {count
                ? t('onboarding.taste.rated', { count })
                : t('onboarding.taste.ratedNone')}
            </p>
            <Link to="/picks" appearance="button" size="cta" fullWidth>
              {t('onboarding.taste.showPicks')}
            </Link>
            <Link to="/picks" appearance="button" variant="ghost" fullWidth>
              {t('onboarding.taste.skip')}
            </Link>
          </div>
        </div>

        <FavoritesPanel />
        <RatingGrid />

        <Separator />
        <div className="flex items-center justify-end gap-4">
          <Link to="/picks" appearance="button" variant="ghost">
            {t('onboarding.taste.skip')}
          </Link>
          <Link to="/picks" appearance="button" size="cta">
            {t('onboarding.taste.showPicks')}
          </Link>
        </div>
      </main>
    </>
  )
}
