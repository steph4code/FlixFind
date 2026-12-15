import type { ComponentProps } from 'react'
import type { LucideIcon } from 'lucide-react'
import { Input as InputPrimitive } from '@/components/shadcn/input'
import { cn } from '@/lib/utils'

type InputProps = ComponentProps<typeof InputPrimitive> & {
  /** Decorative icon inside the left edge, for example a magnifier on a search field. Not clickable. */
  leadingIcon?: LucideIcon
}

export function Input({
  className,
  leadingIcon: LeadingIcon,
  ...props
}: InputProps) {
  const input = (
    <InputPrimitive
      className={cn(
        'h-cta rounded-field border-[1.5px] border-control bg-ink-deep px-4 text-base text-white shadow-none',
        'placeholder:text-haze md:text-base',
        'aria-invalid:border-error aria-invalid:ring-0',
        LeadingIcon && 'pl-12',
        className,
      )}
      {...props}
    />
  )

  if (!LeadingIcon) return input

  return (
    <div className="relative w-full">
      <LeadingIcon
        aria-hidden="true"
        className="pointer-events-none absolute top-1/2 left-4 size-5 -translate-y-1/2 text-haze"
      />
      {input}
    </div>
  )
}
