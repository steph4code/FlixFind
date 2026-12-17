import { useTranslation } from 'react-i18next'
import { GlobeLoader } from '@/components/globe-loader'
import { SkeletonTiles } from '@/components/skeleton-tiles'

type PicksLoadingProps = {
  /** The moods the person chose, already translated. Named in the subtitle. */
  moodLabels: string[]
}

/** The full-page wait while the search runs: a globe, "Finding your 10...", and tiles filling up. */
export function PicksLoading({ moodLabels }: PicksLoadingProps) {
  const { t, i18n } = useTranslation()

  const moods = new Intl.ListFormat(i18n.language, {
    style: 'long',
    type: 'conjunction',
  }).format(
    moodLabels
      .map((label) => label.trim().toLocaleLowerCase(i18n.language))
      .filter(Boolean),
  )

  return (
    <main className="flex min-h-screen flex-col items-center justify-center gap-8 bg-ink px-6 py-12 text-center">
      <div role="status" className="sr-only">
        {t('picks.loading.status')}
      </div>
      <GlobeLoader className="size-40 sm:size-52" />
      <div className="flex max-w-xl flex-col gap-3">
        <h1 className="text-4xl font-extrabold text-white sm:text-6xl">
          {t('picks.loading.title')}
        </h1>
        <p className="text-lg text-haze sm:text-xl">
          {moods
            ? t('picks.loading.subtitle', { moods })
            : t('picks.loading.subtitleGeneric')}
        </p>
      </div>
      <SkeletonTiles />
    </main>
  )
}
