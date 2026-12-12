import type { ComponentProps } from 'react'
import { Badge as BadgePrimitive } from '@/components/shadcn/badge'
import { cn } from '@/lib/utils'

/** "chip": a read-only pill for a saved answer. It is not a control; use ToggleGroup to pick. */
type BadgeProps = Omit<ComponentProps<'span'>, 'color'> & {
  variant?: 'chip'
}

export function Badge({ variant = 'chip', className, ...props }: BadgeProps) {
  return (
    <BadgePrimitive
      variant="outline"
      data-variant={variant}
      className={cn(
        'rounded-full border-line-strong bg-ink-deep px-3 py-1.5 text-sm font-medium whitespace-normal text-white',
        className,
      )}
      {...props}
    />
  )
}
