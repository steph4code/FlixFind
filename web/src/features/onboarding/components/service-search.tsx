import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Search } from 'lucide-react'
import { Card, CardContent } from '@/components/card'
import { Input } from '@/components/input'
import { Label } from '@/components/label'
import { ToggleGroup } from '@/components/toggle-group'
import type { ServiceOption } from '../hooks/use-service-options'

type ServiceSearchProps = {
  /** Every service offered, grid and others, in the curated order. */
  options: readonly ServiceOption[]
  /** Ids of the services shown in the main grid. */
  gridIds: ReadonlySet<number>
  /** Ids of all selected services, as strings. */
  value: string[]
  onValueChange: (value: string[]) => void
  disabled?: boolean
}

/**
 * "Don't see yours?" panel. It searches every service. It lists the selected services that are not in
 * the main grid plus the ones that match the search, each once and in the original order, so a pick
 * never moves when the search text changes.
 */
export function ServiceSearch({
  options,
  gridIds,
  value,
  onValueChange,
  disabled,
}: ServiceSearchProps) {
  const { t } = useTranslation()
  const [query, setQuery] = useState('')
  const inputId = useId()

  const needle = query.trim().toLowerCase()
  const matches = needle
    ? options.filter((option) => option.label.toLowerCase().includes(needle))
    : []
  const shown = options.filter(
    (option) =>
      (value.includes(option.value) && !gridIds.has(option.id)) ||
      matches.includes(option),
  )

  const status = needle
    ? matches.length > 0
      ? t('onboarding.where.searchResults', {
          count: matches.length,
          query: query.trim(),
        })
      : t('onboarding.where.searchNone', { query: query.trim() })
    : ''

  return (
    <Card className="py-6">
      <CardContent className="flex flex-col gap-3">
        <Label htmlFor={inputId} className="text-base font-semibold text-white">
          {t('onboarding.where.searchLabel')}
        </Label>
        <Input
          id={inputId}
          type="search"
          leadingIcon={Search}
          className="rounded-full"
          autoComplete="off"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
          placeholder={t('onboarding.where.searchPlaceholder')}
          disabled={disabled}
        />
        <p aria-live="polite" className="min-h-5 text-sm text-haze">
          {status}
        </p>
        {shown.length > 0 ? (
          <ToggleGroup
            type="multiple"
            variant="tile"
            options={shown}
            value={value}
            onValueChange={onValueChange}
            disabled={disabled}
            aria-label={t('onboarding.where.otherServices')}
            className="sm:grid-cols-1 lg:grid-cols-2"
          />
        ) : null}
      </CardContent>
    </Card>
  )
}
