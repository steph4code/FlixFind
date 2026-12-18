import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/card'
import { Link } from '@/components/link'
import { LoadError } from '@/components/load-error'
import { myFiltersQueryOptions, useFilterOptions } from '../../onboarding'
import { useReactionCount } from '../../reactions'
import { recommendationSettingsQueryOptions } from '../../settings'
import { useHomeServices } from '../hooks/use-home-services'
import type { ReactNode } from 'react'

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-0.5">
      <dt className="text-sm text-haze">{label}</dt>
      <dd className="font-medium text-white">{children}</dd>
    </div>
  )
}

/** What the picks will also use from the person's profile, so nothing about it is a surprise. */
export function ProfileCard({ children }: { children?: ReactNode }) {
  const { t } = useTranslation()
  const services = useHomeServices()
  const filters = useQuery(myFiltersQueryOptions())
  const settings = useQuery(recommendationSettingsQueryOptions())
  const options = useFilterOptions()
  const ratedCount = useReactionCount()

  const rating = filters.data?.minRating
  const votes = filters.data?.minVotes
  const ratings =
    rating != null && votes != null
      ? t('home.find.profile.ratingsValue', {
          rating,
          votes: Number(votes).toLocaleString(),
        })
      : rating != null
        ? t('home.find.profile.ratingsRating', { rating })
        : votes != null
          ? t('home.find.profile.ratingsVotes', {
              votes: Number(votes).toLocaleString(),
            })
          : t('home.find.profile.ratingsNone')

  const warningLabels = new Map(
    options.data?.contentWarnings.map((w) => [w.value, w.label]),
  )
  const leftOut = (filters.data?.leaveOut ?? []).map(
    (slug) => warningLabels.get(slug) ?? slug,
  )

  const taste = [
    ratedCount
      ? t('home.find.profile.tasteRatings', { count: ratedCount })
      : t('home.find.profile.tasteNone'),
    settings.data?.includeSeen === false
      ? t('home.find.profile.tasteSeen')
      : null,
  ]
    .filter(Boolean)
    .join(' · ')

  return (
    <Card className="lg:sticky lg:top-6">
      <CardHeader>
        <CardTitle className="text-2xl font-extrabold">
          {t('home.find.profile.title')}
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col gap-6">
        {filters.isError || settings.isError ? (
          <LoadError
            message={t('home.find.profile.loadError')}
            onRetry={() => {
              void filters.refetch()
              void settings.refetch()
            }}
          />
        ) : (
          <dl className="flex flex-col gap-4">
            <Row label={t('home.find.profile.services')}>
              {services.length > 0
                ? services.map((s) => s.name).join(', ')
                : t('home.find.profile.noServices')}
            </Row>
            <Row label={t('home.find.profile.ratings')}>{ratings}</Row>
            <Row label={t('home.find.profile.warnings')}>
              {leftOut.length > 0
                ? t('home.find.profile.warningsValue', {
                    list: leftOut.join(', ').toLowerCase(),
                  })
                : t('home.find.profile.warningsNone')}
            </Row>
            <Row label={t('home.find.profile.taste')}>{taste}</Row>
          </dl>
        )}
        <Link to="/settings">{t('home.find.profile.edit')}</Link>
        {children}
      </CardContent>
    </Card>
  )
}
