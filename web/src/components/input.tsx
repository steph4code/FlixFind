import type { ComponentProps } from 'react'
import { Input as InputPrimitive } from '@/components/shadcn/input'
import { cn } from '@/lib/utils'

export function Input({
  className,
  ...props
}: ComponentProps<typeof InputPrimitive>) {
  return (
    <InputPrimitive
      className={cn(
        'h-cta rounded-field border-[1.5px] border-control bg-ink-deep px-4 text-base text-white shadow-none',
        'placeholder:text-haze md:text-base',
        'aria-invalid:border-error aria-invalid:ring-0',
        className,
      )}
      {...props}
    />
  )
}
