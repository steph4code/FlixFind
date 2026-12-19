import { useState } from 'react'
import { ArrowRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { PosterCard } from '@/components/poster-card'
import { countryName } from '@/lib/country-name'
import { posterUrl } from '@/lib/tmdb'
import { cn } from '@/lib/utils'
import { useVisitorStreaming } from '../hooks/use-visitor-streaming'

/** How many example matches the card cycles through. */
const EXAMPLES = 4

/**
 * An example of what FlixFind does: "Love X? Try Y", with a line on why. The person steps through the first few
 * featured pairs with the dots below. It moves only when asked to, so there is no motion to switch off. Shows nothing
 * until there are pairs.
 */
export function HeroPairingCard() {
  const { t, i18n } = useTranslation()
  const { pairings, serviceNameFor } = useVisitorStreaming()
  const [index, setIndex] = useState(0)

  const examples = pairings.data?.slice(0, EXAMPLES) ?? []
  const pairing = examples[Math.min(index, examples.length - 1)]
  if (!pairing) return null
  const { liked, recommended } = pairing

  return (
    <section
      aria-label={t('home.hero.label')}
      className="flex flex-col gap-5 rounded-card border border-line bg-ink-raised p-6 sm:px-8"
    >
      <div aria-live="polite" className="flex flex-col gap-5">
        <div className="flex flex-wrap items-center gap-x-4 gap-y-3">
          <div className="flex items-center gap-3">
            <div aria-hidden="true" className="w-12 shrink-0">
              <PosterCard
                title={liked.name}
                imageUrl={posterUrl(liked.posterPath, 'w185')}
                className="w-full rounded-field p-0"
              />
            </div>
            <div className="min-w-0">
              <p className="text-sm text-haze">{t('home.hero.love')}</p>
              <p className="font-semibold text-white">
                {t('home.hero.likedTitle', { title: liked.name })}
              </p>
            </div>
          </div>
          <ArrowRight aria-hidden="true" className="size-5 text-marigold" />
          <div className="flex items-center gap-3">
            <div aria-hidden="true" className="w-14 shrink-0">
              <PosterCard
                title={recommended.title}
                imageUrl={posterUrl(recommended.posterPath, 'w185')}
                className="w-full rounded-field p-0"
              />
            </div>
            <div className="min-w-0">
              <p className="text-sm font-medium text-marigold">
                {t('home.hero.try')}
              </p>
              <p className="text-2xl leading-tight font-extrabold text-white">
                {recommended.title}
              </p>
              <p className="text-sm text-haze">
                {[
                  countryName(recommended.originCountry, i18n.language),
                  serviceNameFor(pairing),
                ]
                  .filter(Boolean)
                  .join(' · ')}
              </p>
            </div>
          </div>
        </div>
        <p className="text-white">{pairing.reason}</p>
      </div>

      {examples.length > 1 ? (
        <ul aria-label={t('home.hero.pager')} className="-my-3 -ml-3 flex">
          {examples.map((example, i) => (
            <li key={String(example.pairingId)}>
              <button
                type="button"
                aria-label={t('home.hero.showExample', {
                  number: i + 1,
                  total: examples.length,
                })}
                aria-current={i === index ? 'true' : undefined}
                onClick={() => setIndex(i)}
                className="group grid size-touch place-items-center rounded-full"
              >
                <span
                  aria-hidden="true"
                  className={cn(
                    'h-2 rounded-full transition-all',
                    i === index
                      ? 'w-6 bg-marigold'
                      : 'w-2 bg-line-strong group-hover:bg-haze',
                  )}
                />
              </button>
            </li>
          ))}
        </ul>
      ) : null}
    </section>
  )
}
