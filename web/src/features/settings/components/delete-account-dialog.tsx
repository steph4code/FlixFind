import { useRef, useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogFooter,
  DialogTrigger,
} from '@/components/dialog'
import { FormAlert } from '@/components/form-alert'
import { resetOnboardingState } from '../../onboarding'
import { useDeleteAccount } from '../api/mutations'
import { useSaveStatusStore } from '../store'

/** The "Delete account" button and its confirmation. Cancel has focus first, so Enter never deletes by accident. */
export function DeleteAccountDialog() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const cancelRef = useRef<HTMLButtonElement>(null)
  const mutation = useDeleteAccount()

  function confirm() {
    mutation.mutate(undefined, {
      onSuccess: async () => {
        // Leave the page first, so nothing on it refetches while its data is cleared.
        await navigate({ to: '/' })
        queryClient.clear()
        resetOnboardingState()
        useSaveStatusStore.setState({ sections: {}, counter: 0 })
      },
    })
  }

  return (
    <Dialog
      open={open}
      // The deletion must finish before the dialog can be dismissed.
      onOpenChange={(next) => {
        if (mutation.isPending) return
        if (!next) mutation.reset()
        setOpen(next)
      }}
    >
      <DialogTrigger asChild>
        <Button variant="destructive">
          {t('settings.account.deleteAccount')}
        </Button>
      </DialogTrigger>
      <DialogContent
        title={t('settings.delete.title')}
        description={t('settings.delete.description')}
        hideCloseButton={mutation.isPending}
        onOpenAutoFocus={(event) => {
          event.preventDefault()
          cancelRef.current?.focus()
        }}
      >
        {mutation.isError ? (
          <FormAlert>{t('settings.delete.error')}</FormAlert>
        ) : null}
        <DialogFooter>
          <DialogClose asChild>
            <Button
              ref={cancelRef}
              type="button"
              variant="secondary"
              disabled={mutation.isPending}
            >
              {t('settings.delete.cancel')}
            </Button>
          </DialogClose>
          <Button
            type="button"
            variant="destructive"
            disabled={mutation.isPending || mutation.isSuccess}
            onClick={confirm}
          >
            {mutation.isPending
              ? t('settings.delete.pending')
              : mutation.isError
                ? t('settings.delete.retry')
                : t('settings.delete.confirm')}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
