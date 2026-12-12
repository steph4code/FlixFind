import type { ComponentProps, ReactNode } from 'react'
import { Separator as SeparatorPrimitive } from '@/components/shadcn/separator'
import { cn } from '@/lib/utils'

type SeparatorProps = Omit<
  ComponentProps<typeof SeparatorPrimitive>,
  'decorative' | 'children'
> & {
  /** Visible text centered on the line, for example "or use your email". */
  children?: ReactNode
}

/** A divider. Without children it is a plain decorative line; with children the text is read by screen readers and the lines are hidden from them. */
export function Separator({ className, children, ...props }: SeparatorProps) {
  if (children === undefined || children === null) {
    return (
      <SeparatorPrimitive
        className={cn('bg-line', className)}
        decorative
        {...props}
      />
    )
  }
  return (
    <div className={cn('flex items-center gap-3', className)}>
      <SeparatorPrimitive className="flex-1 bg-line" decorative {...props} />
      <span className="text-xs text-haze">{children}</span>
      <SeparatorPrimitive className="flex-1 bg-line" decorative {...props} />
    </div>
  )
}
