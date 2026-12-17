import { useQuery } from '@tanstack/react-query'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { LoadError } from '@/components/load-error'
import { TitleCredits } from '@/components/title-credits'
import type { WatchlistTitleDto } from '@/lib/api/generated/types.gen'
import { useMyServices } from '../../onboarding'
import { watchlistTitlesQueryOptions } from '../api/queries'
import { useExitingRows, withExiting } from '../hooks/use-exiting-rows'
import { useWatchlist } from '../hooks/use-watchlist'
import { pickRandom } from '../pick-random'
import { watchlistRowId } from '../row-id'
import { isFiltered, useWatchlistViewStore } from '../store'
import {
  countOnMyServices,
  countryCodes,
  filterWatchlist,
  sortWatchlist,
} from '../watchlist-filters'
import { EmptyWatchlist } from './empty-watchlist'
import { WatchlistFilters } from './watchlist-filters'
import { WatchlistLoading } from './watchlist-loading'
import { WatchlistRow } from './watchlist-row'

const prefersReducedMotion = () =>
  typeof window.matchMedia === 'function' &&
  window.matchMedia('(prefers-reduced-motion: reduce)').matches

/** The person's saved titles: a summary, filters and sort, and one row for each title. */
export function WatchlistPage() {
  const { t, i18n } = useTranslation()
  const list = useQuery(watchlistTitlesQueryOptions())
  const myServices = useMyServices()
  const view = useWatchlistViewStore()
  const { kind, onlyMine, country, sort } = view
  const watchlist = useWatchlist()

  const [status, setStatus] = useState('')
  const [highlightedId, setHighlightedId] = useState<string | null>(null)

  const saved = list.data
  const exiting = useExitingRows(saved, (item) => {
    watchlist.add(item.titleId, item.source)
    setStatus(t('watchlist.status.restored', { title: item.title }))
  })
  const shown = useMemo(
    () =>
      saved
        ? sortWatchlist(
            filterWatchlist(
              withExiting(saved, exiting.exits),
              { kind, onlyMine, country },
              myServices,
            ),
            sort,
            i18n.language,
          )
        : [],
    [
      saved,
      exiting.exits,
      kind,
      onlyMine,
      country,
      sort,
      myServices,
      i18n.language,
    ],
  )

  const leave = (item: WatchlistTitleDto, reason: 'watched' | 'removed') => {
    watchlist.remove(item.titleId)
    exiting.leave(item, reason)
    setStatus(t(`watchlist.status.${reason}`, { title: item.title }))
  }

  const pickOne = () => {
    // Only rows that are still on the list, and not the one picked last time when there is another.
    const choices = shown.filter((item) => !exiting.exitOf(item.titleId))
    const others = choices.filter(
      (item) => String(item.titleId) !== highlightedId,
    )
    const choice = pickRandom(others.length > 0 ? others : choices)
    if (!choice) return
    const id = String(choice.titleId)
    setHighlightedId(id)
    setStatus(t('watchlist.status.picked', { title: choice.title }))
    const row = document.getElementById(watchlistRowId(id))
    row?.scrollIntoView({
      behavior: prefersReducedMotion() ? 'auto' : 'smooth',
      block: 'center',
    })
    row?.focus({ preventScroll: true })
  }

  if (list.isError) {
    return (
      <main className="mx-auto flex max-w-6xl flex-col gap-6 px-6 py-10">
        <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
          {t('watchlist.title')}
        </h1>
        <LoadError
          message={t('watchlist.loadError.message')}
          onRetry={() => void list.refetch()}
        />
      </main>
    )
  }
  if (!saved) return <WatchlistLoading />

  // A row that is still asking "How was it?" or offering undo keeps the page from looking empty.
  const isEmpty = saved.length === 0 && exiting.exits.size === 0

  const titleName = (id: string) =>
    saved.find((item) => String(item.titleId) === id)?.title

  return (
    <main className="mx-auto flex max-w-6xl flex-col gap-8 px-6 py-10">
      <div className="flex flex-col gap-3">
        <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
          {t('watchlist.title')}
        </h1>
        {!isEmpty ? (
          <div className="flex flex-wrap items-center justify-between gap-4">
            <p className="text-lg text-haze">
              {t('watchlist.summary', {
                saved: saved.length,
                mine: countOnMyServices(saved, myServices),
              })}
            </p>
            {shown.length > 0 ? (
              <Button variant="secondary" onClick={pickOne}>
                {t('watchlist.pick')}
              </Button>
            ) : null}
          </div>
        ) : null}
      </div>
      <p role="status" className="sr-only">
        {status}
      </p>

      {isEmpty ? (
        <EmptyWatchlist variant="empty" />
      ) : (
        <>
          <WatchlistFilters
            kind={kind}
            onlyMine={onlyMine}
            country={country}
            sort={sort}
            countries={countryCodes(saved)}
            onFiltersChange={view.setFilters}
            onSortChange={view.setSort}
          />
          {shown.length === 0 && isFiltered(view) ? (
            <EmptyWatchlist variant="filtered" onClear={view.clearFilters} />
          ) : (
            <ul
              aria-label={t('watchlist.list')}
              className="grid grid-cols-1 gap-4 lg:grid-cols-2"
            >
              {shown.map((title) => (
                <WatchlistRow
                  key={String(title.titleId)}
                  title={title}
                  myServices={myServices}
                  titleName={titleName}
                  exit={exiting.exitOf(title.titleId)}
                  highlighted={String(title.titleId) === highlightedId}
                  onWatched={() => leave(title, 'watched')}
                  onRemove={() => leave(title, 'removed')}
                  onUndo={() => exiting.undo(title.titleId)}
                  onDismiss={() => exiting.dismiss(title.titleId)}
                  onHighlightEnd={() => setHighlightedId(null)}
                />
              ))}
            </ul>
          )}
          <TitleCredits />
        </>
      )}
    </main>
  )
}
