import { useRef } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ChevronLeft, ChevronRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { LoadError } from '@/components/load-error'
import { useWatchlist } from '../../watchlist'
import { pairingsQueryOptions } from '../api/queries'
import { useHomeServices } from '../hooks/use-home-services'
import { PairingCard } from './pairing-card'

const arrowStyles = 'size-touch w-touch px-0'

/**
 * "If you like…": hand-picked pairs, each a well-known title matched with one from another part of the world.
 * Scrolls sideways, with buttons for people who don't swipe. Shows nothing when there are no pairs to offer.
 */
export function PairingsRow() {
  const { t } = useTranslation()
  const pairings = useQuery(pairingsQueryOptions())
  const services = useHomeServices()
  const watchlist = useWatchlist()
  const scroller = useRef<HTMLUListElement>(null)

  function scrollBy(direction: 1 | -1) {
    const el = scroller.current
    if (!el) return
    const reduced = window.matchMedia(
      '(prefers-reduced-motion: reduce)',
    ).matches
    el.scrollBy({
      left: direction * el.clientWidth * 0.9,
      behavior: reduced ? 'auto' : 'smooth',
    })
  }

  if (pairings.isSuccess && pairings.data.length === 0) return null

  return (
    <section aria-labelledby="pairings-heading" className="flex flex-col gap-6">
      <div className="flex items-end justify-between gap-4">
        <div className="flex flex-col gap-1">
          <h2
            id="pairings-heading"
            className="text-3xl font-extrabold tracking-tight text-white"
          >
            {t('home.pairings.title')}
          </h2>
          <p className="text-haze">{t('home.pairings.subtitle')}</p>
        </div>
        {pairings.isSuccess ? (
          <div className="flex gap-2">
            <Button
              type="button"
              variant="secondary"
              className={arrowStyles}
              aria-label={t('home.pairings.previous')}
              onClick={() => scrollBy(-1)}
            >
              <ChevronLeft aria-hidden="true" className="size-5" />
            </Button>
            <Button
              type="button"
              variant="secondary"
              className={arrowStyles}
              aria-label={t('home.pairings.next')}
              onClick={() => scrollBy(1)}
            >
              <ChevronRight aria-hidden="true" className="size-5" />
            </Button>
          </div>
        ) : null}
      </div>

      {pairings.isError ? (
        <LoadError
          message={t('home.pairings.loadError')}
          onRetry={() => void pairings.refetch()}
        />
      ) : pairings.isPending ? (
        <p className="text-haze" role="status">
          {t('home.pairings.loading')}
        </p>
      ) : (
        <>
          <ul
            ref={scroller}
            className="-mx-1 flex snap-x snap-mandatory gap-5 overflow-x-auto px-1 pb-2"
          >
            {pairings.data.map((pairing) => (
              <li
                key={String(pairing.pairingId)}
                className="w-[min(88vw,26rem)] shrink-0 snap-start"
              >
                <PairingCard
                  pairing={pairing}
                  myServices={services}
                  saved={watchlist.has(pairing.recommended.titleId)}
                  onToggleSaved={() =>
                    watchlist.toggle(
                      pairing.recommended.titleId,
                      `liked:${pairing.liked.titleId}`,
                    )
                  }
                />
              </li>
            ))}
          </ul>
          {watchlist.isSaveError ? (
            <p className="text-sm text-error-text" role="alert">
              {t('home.pairings.saveError')}
            </p>
          ) : null}
          <p className="text-sm text-haze">{t('credits.justwatch')}</p>
        </>
      )}
    </section>
  )
}
