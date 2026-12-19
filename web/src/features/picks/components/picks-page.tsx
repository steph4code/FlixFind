import { useMyServices, useWhereStore } from '../../onboarding'
import { useFilterChips } from '../hooks/use-filter-chips'
import { useMoodLabels } from '../hooks/use-mood-labels'
import { useSearchNotes } from '../hooks/use-search-notes'
import { useSearchFilters } from '../hooks/use-search-filters'
import { useSearchPages } from '../hooks/use-search-pages'
import { useSearchText } from '../hooks/use-search-text'
import { useVisibleCount } from '../hooks/use-visible-count'
import { PicksLoadError } from './load-error'
import { PicksLoading } from './picks-loading'
import { PicksResults } from './picks-results'

/** The picks screen: finds the picks, then shows them ten at a time with where each one streams for you. */
export function PicksPage() {
  const text = useSearchText()
  const notes = useSearchNotes()
  const moodLabels = useMoodLabels()
  const chips = useFilterChips()
  const myServices = useMyServices()
  const country = useWhereStore((s) => s.homeCountry)
  const filters = useSearchFilters()
  const search = useSearchPages(text, country ?? undefined, filters, notes)
  const { visible, canShowMore, isFetchingMore, showMore } = useVisibleCount({
    items: search.titles,
    hasNextPage: search.hasNextPage,
    isFetchingNextPage: search.isFetchingNextPage,
    fetchNextPage: search.fetchNextPage,
    resetKey: JSON.stringify([text, filters]),
  })

  if (search.isLoadError) return <PicksLoadError onRetry={search.retry} />
  if (search.isLoading) return <PicksLoading moodLabels={moodLabels} />

  return (
    <>
      <PicksResults
        titles={visible}
        myServices={myServices}
        moodLabels={moodLabels}
        chips={chips}
        notes={notes}
        canShowMore={canShowMore}
        isFetchingMore={isFetchingMore}
        onShowMore={showMore}
      />
    </>
  )
}
