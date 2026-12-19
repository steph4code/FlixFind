import { useTranslation } from 'react-i18next'
import type { TitleCardDto } from '@/lib/api/generated/types.gen'
import type { OwnedService } from '../../onboarding'
import { countCountries } from '../pick-meta'
import { EmptyResults } from './empty-results'
import { PickCard } from './pick-card'
import { PicksHeader } from './picks-header'
import { ShowMore } from './show-more'

type PicksResultsProps = {
  /** The titles to show now, best first. */
  titles: readonly TitleCardDto[]
  myServices: readonly OwnedService[]
  /** The mood labels the person chose, already translated. */
  moodLabels: readonly string[]
  /** The answers behind the picks, already translated. */
  chips: readonly string[]
  /** What the person typed in the notes box. Empty when nothing. */
  notes?: string
  canShowMore: boolean
  isFetchingMore: boolean
  onShowMore: () => void
}

/** The results themselves: heading, the best match large, the rest in a grid, and the way to see more. */
export function PicksResults({
  titles,
  myServices,
  moodLabels,
  chips,
  notes = '',
  canShowMore,
  isFetchingMore,
  onShowMore,
}: PicksResultsProps) {
  const { t } = useTranslation()

  return (
    <main className="mx-auto flex max-w-6xl flex-col gap-8 px-6 py-10">
      <PicksHeader
        moodLabels={moodLabels}
        countryCount={countCountries(titles)}
        chips={chips}
        services={myServices.map((service) => service.name)}
        notes={notes}
      />
      {titles.length === 0 ? (
        <EmptyResults />
      ) : (
        <>
          <ol
            role="list"
            aria-label={t('picks.results.list')}
            className="grid grid-cols-1 items-start gap-4 md:grid-cols-3"
          >
            {titles.map((title, index) => (
              <PickCard
                key={String(title.titleId)}
                title={title}
                rank={index + 1}
                featured={index === 0}
                myServices={myServices}
                className={index === 0 ? 'md:col-span-3' : undefined}
              />
            ))}
          </ol>
          {canShowMore ? (
            <ShowMore onShowMore={onShowMore} isLoading={isFetchingMore} />
          ) : null}
        </>
      )}
    </main>
  )
}
