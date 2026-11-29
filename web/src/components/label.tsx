import type { ComponentProps, ReactNode } from 'react'
import { Label as LabelPrimitive } from '@/components/shadcn/label'
import { cn } from '@/lib/utils'

type LabelProps = ComponentProps<typeof LabelPrimitive> & {
  /** Muted text after the label, for example "(optional)". Pass the translated string. */
  optionalText?: ReactNode
}

export function Label({
  className,
  children,
  optionalText,
  ...props
}: LabelProps) {
  return (
    <LabelPrimitive
      className={cn(
        'text-[15px] leading-snug font-medium text-foreground',
        className,
      )}
      {...props}
    >
      {children}
      {optionalText ? (
        <span className="font-normal text-haze">{optionalText}</span>
      ) : null}
    </LabelPrimitive>
  )
}
