import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Card, CardContent, CardHeader } from '@/components/card'
import { LoadError } from '@/components/load-error'

type QueryState = {
  isPending: boolean
  isError: boolean
  data?: unknown
  refetch: () => unknown
}

type SettingsSectionProps = {
  /** The anchor the page's nav links to. */
  id: string
  title: string
  /** One line under the title. Leave it out when the title says enough. */
  description?: string
  /** What the section needs before it can show its controls. Each card loads and fails on its own. */
  queries?: readonly QueryState[]
  children: ReactNode
}

/** A rounded card with a heading and a line of help, and its own loading and error state. */
export function SettingsSection({
  id,
  title,
  description,
  queries = [],
  children,
}: SettingsSectionProps) {
  const { t } = useTranslation()
  const headingId = `${id}-heading`
  // A failed refresh keeps the data, so only a load with nothing to show counts as an error.
  const failed = queries.filter((query) => query.isError && !query.data)
  const loading = queries.some((query) => query.isPending)

  return (
    <section
      id={id}
      aria-labelledby={headingId}
      className="scroll-mt-6 motion-safe:scroll-smooth"
    >
      <Card>
        <CardHeader className="gap-1">
          <h2 id={headingId} className="text-2xl font-bold text-white">
            {title}
          </h2>
          {description ? <p className="text-haze">{description}</p> : null}
        </CardHeader>
        <CardContent className="flex flex-col gap-5">
          {failed.length > 0 ? (
            <LoadError
              message={t('settings.loadError')}
              onRetry={() => failed.forEach((query) => void query.refetch())}
            />
          ) : loading ? (
            <p className="text-haze" role="status">
              {t('settings.loading')}
            </p>
          ) : (
            children
          )}
        </CardContent>
      </Card>
    </section>
  )
}
