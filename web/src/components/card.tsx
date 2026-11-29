import type { ComponentProps } from 'react'
import {
  Card as CardPrimitive,
  CardContent as CardContentPrimitive,
  CardDescription as CardDescriptionPrimitive,
  CardFooter as CardFooterPrimitive,
  CardHeader as CardHeaderPrimitive,
  CardTitle as CardTitlePrimitive,
} from '@/components/shadcn/card'
import { cn } from '@/lib/utils'

// Each part is a thin wrapper: it applies the FlixFind tokens and still accepts className,
// which is merged last so a feature can override (for example, drop the padding).

export function Card({ className, ...props }: ComponentProps<'div'>) {
  return (
    <CardPrimitive
      className={cn(
        'rounded-card border-line bg-ink-raised py-8 shadow-none',
        className,
      )}
      {...props}
    />
  )
}

export function CardHeader({ className, ...props }: ComponentProps<'div'>) {
  return <CardHeaderPrimitive className={cn('px-8', className)} {...props} />
}

export function CardTitle({ className, ...props }: ComponentProps<'div'>) {
  return (
    <CardTitlePrimitive
      className={cn('text-xl text-white', className)}
      {...props}
    />
  )
}

export function CardDescription({
  className,
  ...props
}: ComponentProps<'div'>) {
  return (
    <CardDescriptionPrimitive
      className={cn('text-haze', className)}
      {...props}
    />
  )
}

export function CardContent({ className, ...props }: ComponentProps<'div'>) {
  return <CardContentPrimitive className={cn('px-8', className)} {...props} />
}

export function CardFooter({ className, ...props }: ComponentProps<'div'>) {
  return <CardFooterPrimitive className={cn('px-8', className)} {...props} />
}
