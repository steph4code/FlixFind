import { useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogFooter,
} from '@/components/dialog'
import { FormAlert } from '@/components/form-alert'
import { LoadError } from '@/components/load-error'
import { getAccountQueryKey } from '@/lib/api/generated/@tanstack/react-query.gen'
import type { Subtitles } from '@/lib/api/generated/types.gen'
import {
  accountQueryOptions,
  myServicesQueryOptions,
  useSaveServices,
  useWhereStore,
  whereYouWatchSchema,
  type WhereYouWatchValues,
} from '../../onboarding'
import {
  recommendationSettingsQueryOptions,
  SubtitlesField,
  useSaveRecommendationSettings,
  WhereFields,
} from '../../settings'

type WhereYouWatchDialogProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
}

type FormProps = {
  saved: WhereYouWatchValues
  savedSubtitles: Subtitles
  onSaved: () => void
}

/** The fields and buttons. Mounted only while the dialog is open, so each visit starts from what is saved. */
function WhereYouWatchForm({ saved, savedSubtitles, onSaved }: FormProps) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const setWhere = useWhereStore((s) => s.setWhere)
  const saveServices = useSaveServices()
  const saveSettings = useSaveRecommendationSettings()
  const [where, setWhereValues] = useState(saved)
  const [subtitles, setSubtitles] = useState(savedSubtitles)
  const [failed, setFailed] = useState(false)
  const [saving, setSaving] = useState(false)

  const valid = whereYouWatchSchema.safeParse(where).success

  async function save() {
    setFailed(false)
    setSaving(true)
    try {
      const whereChanged =
        where.homeCountry !== saved.homeCountry ||
        where.serviceIds.join() !== saved.serviceIds.join()
      if (whereChanged) {
        await saveServices.mutateAsync({ body: where })
        setWhere({
          homeCountry: where.homeCountry,
          serviceIds: where.serviceIds,
          countryGuessed: false,
        })
      }
      if (subtitles !== savedSubtitles) {
        await saveSettings.mutateAsync({ subtitles })
        await queryClient.invalidateQueries({ queryKey: getAccountQueryKey() })
      }
      onSaved()
    } catch {
      setFailed(true)
    } finally {
      setSaving(false)
    }
  }

  return (
    <>
      <WhereFields value={where} onChange={setWhereValues} />

      <div className="flex flex-col gap-3">
        <h3 className="text-base font-semibold text-white">
          {t('home.where.subtitlesLabel')}
        </h3>
        <SubtitlesField value={subtitles} onValueChange={setSubtitles} />
        <p className="text-sm text-haze">{t('home.where.subtitlesHint')}</p>
      </div>

      {failed ? <FormAlert>{t('home.where.saveError')}</FormAlert> : null}

      <DialogFooter className="sm:justify-end">
        <DialogClose asChild>
          <Button type="button" variant="secondary" disabled={saving}>
            {t('home.where.cancel')}
          </Button>
        </DialogClose>
        <Button type="button" disabled={saving || !valid} onClick={save}>
          {saving ? t('home.where.saving') : t('home.where.save')}
        </Button>
      </DialogFooter>
    </>
  )
}

/**
 * "Where you watch": the home country, streaming services and subtitles default, saved to the person's profile
 * only when they press Save. Cancel or closing leaves everything as it was.
 */
export function WhereYouWatchDialog({
  open,
  onOpenChange,
}: WhereYouWatchDialogProps) {
  const { t } = useTranslation()
  const account = useQuery(accountQueryOptions())
  const mine = useQuery(myServicesQueryOptions())
  const settings = useQuery(recommendationSettingsQueryOptions())
  const queries = [account, mine, settings]
  const failed = queries.some((q) => q.isError)

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        title={t('home.where.title')}
        description={t('home.where.description')}
        className="sm:max-w-2xl"
      >
        {failed ? (
          <LoadError
            message={t('home.where.loadError')}
            onRetry={() => queries.forEach((q) => void q.refetch())}
          />
        ) : account.data && mine.data && settings.data ? (
          <WhereYouWatchForm
            saved={{
              homeCountry: account.data.homeCountry ?? '',
              serviceIds: mine.data.serviceIds
                .map(Number)
                .sort((a, b) => a - b),
            }}
            savedSubtitles={settings.data.subtitles}
            onSaved={() => onOpenChange(false)}
          />
        ) : (
          <p className="text-haze" role="status">
            {t('home.where.loading')}
          </p>
        )}
      </DialogContent>
    </Dialog>
  )
}
