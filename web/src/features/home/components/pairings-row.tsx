import { useRef, type ReactNode } from 'react'
import { useQuery, type UseQueryResult } from '@tanstack/react-query'
import { ChevronLeft, ChevronRight } from 'lucide-react'
import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { LoadError } from '@/components/load-error'
import type { PairingDto } from '@/lib/api/generated/types.gen'
import { useWatchlist } from '../../watchlist'
import { pairingsQueryOptions } from '../api/queries'
import { useHomeServices } from '../hooks/use-home-services'
import { useVisitorStreaming } from '../hooks/use-visitor-streaming'
import { firstOwnedService } from '@/lib/title-meta'
import { PairingCard } from './pairing-card'

const arrowStyles = 'size-touch w-touch px-0'

type PairingsSectionProps = {
  pairings: UseQueryResult<PairingDto[]>
  renderCard: (pairing: PairingDto) => ReactNode
  /** Shown under the cards, for example why a save failed. */
  notice?: ReactNode
}

/**
 * The "If you like…" section: a heading, and the cards in a row that scrolls sideways, with buttons for people who
 * don't swipe. Shows nothing when there are no pairs to offer. What goes in each card is up to `renderCard`.
 */
function PairingsSection({
  pairings,
  renderCard,
  notice,
}: PairingsSectionProps) {
  const { t } = useTranslation()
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
            className="-mx-1 flex snap-x snap-mandatory [scrollbar-width:none] gap-5 overflow-x-auto px-1 pb-2 [&::-webkit-scrollbar]:hidden"
          >
            {pairings.data.map((pairing) => (
              <li
                key={String(pairing.pairingId)}
                className="w-[min(88vw,26rem)] shrink-0 snap-start"
              >
                {renderCard(pairing)}
              </li>
            ))}
          </ul>
          {notice}
        </>
      )}
    </section>
  )
}

/** "Netflix" when one of the person's services carries the suggestion, otherwise a plain "Not on your services". */
function streamingLine(
  pairing: PairingDto,
  services: ReturnType<typeof useHomeServices>,
  t: TFunction,
) {
  const service = firstOwnedService(pairing.recommended, services)
  return service
    ? t('home.pairings.onService', { service: service.name })
    : t('home.pairings.notOnYourServices')
}

/** "If you like…" for someone signed in: each card says where the suggestion streams for them and can be saved. */
export function PairingsRow() {
  const { t } = useTranslation()
  const pairings = useQuery(pairingsQueryOptions())
  const services = useHomeServices()
  const watchlist = useWatchlist()

  return (
    <PairingsSection
      pairings={pairings}
      renderCard={(pairing) => (
        <PairingCard
          pairing={pairing}
          streaming={streamingLine(pairing, services, t)}
          saved={watchlist.has(pairing.recommended.titleId)}
          onToggleSaved={() =>
            watchlist.toggle(
              pairing.recommended.titleId,
              `liked:${pairing.liked.titleId}`,
            )
          }
        />
      )}
      notice={
        watchlist.isSaveError ? (
          <p className="text-sm text-error-text" role="alert">
            {t('home.pairings.saveError')}
          </p>
        ) : null
      }
    />
  )
}

/**
 * "If you like…" for a visitor: the same cards, each with one service that carries it, a guess from the browser's
 * region. There is no save button: saving needs an account.
 */
export function FeaturedPairingsRow() {
  const { pairings, serviceNameFor } = useVisitorStreaming()

  return (
    <PairingsSection
      pairings={pairings}
      renderCard={(pairing) => (
        <PairingCard pairing={pairing} streaming={serviceNameFor(pairing)} />
      )}
    />
  )
}
