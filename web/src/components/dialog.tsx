import type { ComponentProps, ReactNode } from 'react'
import { X } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import {
  Dialog as DialogPrimitive,
  DialogClose as DialogClosePrimitive,
  DialogContent as DialogContentPrimitive,
  DialogDescription as DialogDescriptionPrimitive,
  DialogFooter as DialogFooterPrimitive,
  DialogHeader as DialogHeaderPrimitive,
  DialogTitle as DialogTitlePrimitive,
  DialogTrigger as DialogTriggerPrimitive,
} from '@/components/shadcn/dialog'
import { cn } from '@/lib/utils'

export function Dialog(props: ComponentProps<typeof DialogPrimitive>) {
  return <DialogPrimitive {...props} />
}

export function DialogTrigger(
  props: ComponentProps<typeof DialogTriggerPrimitive>,
) {
  return <DialogTriggerPrimitive {...props} />
}

export function DialogClose(
  props: ComponentProps<typeof DialogClosePrimitive>,
) {
  return <DialogClosePrimitive {...props} />
}

type DialogContentProps = Omit<
  ComponentProps<typeof DialogContentPrimitive>,
  'title' | 'showCloseButton'
> & {
  /** Already translated. It names the dialog for screen readers, so it is always required. */
  title: ReactNode
  /** Already translated. Read out after the title. */
  description: ReactNode
  /** Hide the corner close button, for a dialog that must finish what it started (it still closes with Esc unless prevented). */
  hideCloseButton?: boolean
}

/**
 * A modal dialog that traps focus, closes on Esc and gives focus back to what opened it. The title and
 * description are required props, so the dialog is always labelled. Pass the body as children and
 * the buttons in a `DialogFooter`.
 */
export function DialogContent({
  title,
  description,
  hideCloseButton,
  className,
  children,
  ...props
}: DialogContentProps) {
  const { t } = useTranslation()
  return (
    <DialogContentPrimitive
      showCloseButton={false}
      className={cn(
        'max-h-[calc(100dvh-2rem)] gap-5 overflow-y-auto rounded-card border-line bg-ink-raised p-6 text-white sm:p-8',
        'motion-reduce:animate-none motion-reduce:duration-0',
        className,
      )}
      {...props}
    >
      <DialogHeaderPrimitive className="gap-2 pr-12 text-left">
        <DialogTitlePrimitive className="text-2xl leading-tight font-bold text-white">
          {title}
        </DialogTitlePrimitive>
        <DialogDescriptionPrimitive className="text-base text-haze">
          {description}
        </DialogDescriptionPrimitive>
      </DialogHeaderPrimitive>
      {children}
      {hideCloseButton ? null : (
        <DialogClosePrimitive
          aria-label={t('dialog.close')}
          className="absolute top-3 right-3 inline-flex size-touch items-center justify-center rounded-full text-haze hover:bg-ink-selected hover:text-white"
        >
          <X aria-hidden="true" className="size-5" />
        </DialogClosePrimitive>
      )}
    </DialogContentPrimitive>
  )
}

export function DialogFooter({
  className,
  ...props
}: ComponentProps<typeof DialogFooterPrimitive>) {
  return (
    <DialogFooterPrimitive
      className={cn('flex-col-reverse gap-3 sm:flex-row', className)}
      {...props}
    />
  )
}
