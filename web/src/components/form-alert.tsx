import type { ReactNode } from 'react'
import { cn } from '@/lib/utils'

type FormAlertProps = {
  children: ReactNode
  className?: string
}

/** A message about the whole form that screen readers announce, such as "That code isn't right." */
export function FormAlert({ children, className }: FormAlertProps) {
  return (
    <div
      role="alert"
      className={cn(
        'rounded-field border border-error bg-error-panel p-4 text-sm text-error-text',
        className,
      )}
    >
      {children}
    </div>
  )
}
