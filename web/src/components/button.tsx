import type { ComponentProps } from 'react'
import { Button as ButtonPrimitive } from '@/components/shadcn/button'
import {
  buttonVariants,
  type ButtonVariantProps,
} from '@/components/button-variants'
import { cn } from '@/lib/utils'

type ButtonProps = Omit<
  ComponentProps<typeof ButtonPrimitive>,
  'variant' | 'size'
> &
  ButtonVariantProps

export function Button({
  className,
  variant,
  size,
  fullWidth,
  ...props
}: ButtonProps) {
  return (
    <ButtonPrimitive
      className={cn(buttonVariants({ variant, size, fullWidth }), className)}
      {...props}
    />
  )
}
