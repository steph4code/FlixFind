import type { ComponentPropsWithRef } from 'react'
import { createLink, type LinkComponent } from '@tanstack/react-router'
import {
  buttonVariants,
  type ButtonVariantProps,
} from '@/components/button-variants'
import { cn } from '@/lib/utils'

type AnchorProps = ComponentPropsWithRef<'a'> &
  ButtonVariantProps & {
    /** "text" is an underlined-on-hover marigold link; "button" looks like a Button but stays an <a>. */
    appearance?: 'text' | 'button'
  }

function Anchor({
  appearance = 'text',
  variant,
  size,
  fullWidth,
  className,
  ...props
}: AnchorProps) {
  return (
    <a
      className={cn(
        appearance === 'button'
          ? buttonVariants({ variant, size, fullWidth })
          : 'underline-offset-4 hover:underline',
        className,
      )}
      {...props}
    />
  )
}

const RouterAnchor = createLink(Anchor)

export const Link: LinkComponent<typeof Anchor> = (props) => (
  <RouterAnchor preload="intent" {...props} />
)
