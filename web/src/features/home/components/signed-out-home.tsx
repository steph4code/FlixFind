import { useNavigate } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { SiteHeader } from '@/components/site-header'
import { useDayPeriod } from '@/lib/use-time-of-day'
import { FindPicksForm } from '../../onboarding'
import { HeroPairingCard } from './hero-pairing-card'
import { HowItWorks } from './how-it-works'
import { FeaturedPairingsRow } from './pairings-row'

/**
 * The home page for a visitor: the pitch with an example match, the mood questions that lead to the sign-up page, a
 * band of "if you like" pairs and a short explainer. The answers are saved in the draft, so the sign-up page can show
 * them.
 */
export function SignedOutHome() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const period = useDayPeriod()

  return (
    <>
      <SiteHeader />
      <main>
        <div className="mx-auto grid max-w-6xl grid-cols-1 gap-12 px-6 pt-8 pb-8 lg:grid-cols-2 lg:items-start lg:gap-16 lg:pt-10 lg:pb-10">
          <div className="flex flex-col gap-8">
            <div className="flex flex-col gap-5">
              <p className="text-sm font-semibold tracking-widest text-marigold uppercase">
                {t('home.eyebrow')}
              </p>
              <h1 className="text-5xl leading-[0.95] font-extrabold tracking-tighter text-white sm:text-6xl lg:text-7xl">
                {t('home.headline')}
              </h1>
            </div>
            <p className="max-w-md text-xl text-haze">{t('home.intro')}</p>
            <HeroPairingCard />
          </div>
          <FindPicksForm
            className="shadow-2xl shadow-ink-deep"
            title={t(`home.signedOut.title.${period}`)}
            onSubmit={() => void navigate({ to: '/onboarding/account' })}
          />
        </div>

        <div className="border-y border-line bg-ink-raised/40">
          <div className="mx-auto max-w-6xl px-6 py-8 lg:py-10">
            <FeaturedPairingsRow />
          </div>
        </div>

        <div className="mx-auto max-w-6xl px-6 py-8 lg:py-10">
          <HowItWorks />
        </div>
      </main>
    </>
  )
}
