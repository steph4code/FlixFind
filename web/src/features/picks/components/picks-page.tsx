import { AppHeader } from '@/components/app-header'
import { useCurrentUser } from '@/lib/auth/use-current-user'
import { useMyServices, useWhereStore } from '../../onboarding'
import { useFilterChips } from '../hooks/use-filter-chips'
import { useMoodLabels } from '../hooks/use-mood-labels'
import { useSearchPages } from '../hooks/use-search-pages'
import { useSearchText } from '../hooks/use-search-text'
import { useVisibleCount } from '../hooks/use-visible-count'
import { PicksLoadError } from './load-error'
import { PicksLoading } from './picks-loading'
import { PicksResults } from './picks-results'

/** The picks screen: finds the picks, then shows them ten at a time with where each one streams for you. */
export function PicksPage() {
  const text = useSearchText()
  const moodLabels = useMoodLabels()
  const chips = useFilterChips()
  const myServices = useMyServices()
  const user = useCurrentUser()
  const country = useWhereStore((s) => s.homeCountry)
  const search = useSearchPages(text, country ?? undefined)
  const { visible, canShowMore, isFetchingMore, showMore } = useVisibleCount({
    items: search.titles,
    hasNextPage: search.hasNextPage,
    isFetchingNextPage: search.isFetchingNextPage,
    fetchNextPage: search.fetchNextPage,
    resetKey: text,
  })

  if (search.isLoadError) return <PicksLoadError onRetry={search.retry} />
  if (search.isLoading) return <PicksLoading moodLabels={moodLabels} />

  return (
    <>
      <AppHeader email={user.data?.email} />
      <PicksResults
        titles={visible}
        myServices={myServices}
        moodLabels={moodLabels}
        chips={chips}
        canShowMore={canShowMore}
        isFetchingMore={isFetchingMore}
        onShowMore={showMore}
      />
    </>
  )
}
