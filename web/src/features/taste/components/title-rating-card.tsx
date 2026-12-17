import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { PosterCard } from '@/components/poster-card'
import { countryName } from '@/lib/country-name'
import type { TitleSummaryDto } from '@/lib/api/generated/types.gen'
import { posterUrl } from '@/lib/tmdb'
import { ReactionPicker } from '@/features/reactions'
import { titleMeta } from '../title-meta'

type TitleRatingCardProps = {
  title: TitleSummaryDto
}

/** One title to rate: its poster, name, and the controls for what the person thought of it. A list item. */
export function TitleRatingCard({ title }: TitleRatingCardProps) {
  const { t, i18n } = useTranslation()
  const [notSeen, setNotSeen] = useState(false)

  return (
    <li className="flex flex-col gap-3">
      {/* The name and country are in the text below, so the poster is only decoration for a screen reader. */}
      <div aria-hidden="true">
        <PosterCard
          title={title.name}
          imageUrl={posterUrl(title.posterPath)}
          tag={countryName(title.originCountry, i18n.language)}
          dimmed={notSeen}
          className="w-full"
        />
      </div>
      <div className="flex flex-col">
        <h3 className="font-semibold text-white">{title.name}</h3>
        <p className="text-sm text-haze">
          {titleMeta(title, t, i18n.language)}
        </p>
      </div>
      <ReactionPicker
        titleId={title.titleId}
        titleName={title.name}
        notSeen={notSeen}
        onNotSeenChange={setNotSeen}
      />
    </li>
  )
}
