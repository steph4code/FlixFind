import type { ComponentProps } from 'react'
import { Textarea as TextareaPrimitive } from '@/components/shadcn/textarea'
import { cn } from '@/lib/utils'

export function Textarea({
  className,
  ...props
}: ComponentProps<typeof TextareaPrimitive>) {
  return (
    <TextareaPrimitive
      className={cn(
        'min-h-21 rounded-field border-[1.5px] border-control bg-ink-deep px-4 py-3.5 text-base shadow-none',
        'placeholder:text-haze md:text-base',
        'aria-invalid:border-error aria-invalid:ring-0',
        className,
      )}
      {...props}
    />
  )
}
