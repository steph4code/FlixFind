import type { ComponentProps } from 'react'
import {
  DropdownMenu,
  DropdownMenuContent as ContentPrimitive,
  DropdownMenuItem as ItemPrimitive,
  DropdownMenuLabel as LabelPrimitive,
  DropdownMenuSeparator as SeparatorPrimitive,
  DropdownMenuTrigger,
} from '@/components/shadcn/dropdown-menu'
import { cn } from '@/lib/utils'

export { DropdownMenu, DropdownMenuTrigger }

/** The floating panel. Aligned to the trigger's right edge by default, for menus at the end of a bar. */
export function DropdownMenuContent({
  className,
  align = 'end',
  ...props
}: ComponentProps<typeof ContentPrimitive>) {
  return (
    <ContentPrimitive
      align={align}
      className={cn(
        'min-w-64 rounded-field border border-line-strong bg-ink-raised p-1 text-white shadow-lg',
        className,
      )}
      {...props}
    />
  )
}

/** Non-interactive heading area, for example who is signed in. */
export function DropdownMenuLabel({
  className,
  ...props
}: ComponentProps<typeof LabelPrimitive>) {
  return <LabelPrimitive className={cn('px-3 py-2', className)} {...props} />
}

/** A choice in the menu. Keeps the 44px touch height. */
export function DropdownMenuItem({
  className,
  ...props
}: ComponentProps<typeof ItemPrimitive>) {
  return (
    <ItemPrimitive
      className={cn(
        'min-h-touch cursor-pointer gap-3 rounded-field px-3 text-base text-white focus:bg-ink-selected focus:text-white',
        className,
      )}
      {...props}
    />
  )
}

export function DropdownMenuSeparator({
  className,
  ...props
}: ComponentProps<typeof SeparatorPrimitive>) {
  return <SeparatorPrimitive className={cn('bg-line', className)} {...props} />
}
