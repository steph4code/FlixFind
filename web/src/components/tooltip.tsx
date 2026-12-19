import type { ReactElement, ReactNode } from 'react'
import {
  Tooltip as TooltipPrimitive,
  TooltipContent,
  TooltipProvider,
  TooltipTrigger,
} from '@/components/shadcn/tooltip'

type TooltipProps = {
  /** The text to show. Already translated. */
  content: ReactNode
  /** The one focusable element the tooltip describes (a button or link). */
  children: ReactElement
}

/** Shows a short hint on hover and on keyboard focus. Only for extra detail; never the only way to learn something. */
export function Tooltip({ content, children }: TooltipProps) {
  return (
    <TooltipProvider delayDuration={200}>
      <TooltipPrimitive>
        <TooltipTrigger asChild>{children}</TooltipTrigger>
        <TooltipContent className="rounded-field border border-line-strong bg-ink-deep px-3 py-2 text-sm text-white [&_svg]:hidden!">
          {content}
        </TooltipContent>
      </TooltipPrimitive>
    </TooltipProvider>
  )
}
