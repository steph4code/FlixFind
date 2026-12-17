import type { ReactNode } from 'react'
import { X } from 'lucide-react'
import { Badge } from '@/components/badge'
import { cn } from '@/lib/utils'

type RemovableChipProps = {
  /** Already translated or a title name. */
  children: ReactNode
  /** Something small before the text, such as a poster thumbnail. Decorative. */
  leading?: ReactNode
  /** Names the remove button, for example "Remove Dark". */
  removeLabel: string
  onRemove: () => void
  disabled?: boolean
  className?: string
}

/** A chip for something the person added, with a button to take it back off (44px tap target). */
export function RemovableChip({
  children,
  leading,
  removeLabel,
  onRemove,
  disabled,
  className,
}: RemovableChipProps) {
  return (
    <Badge
      className={cn(
        'h-touch items-center gap-2 border-marigold py-0 pr-1 pl-1.5 text-[15px] font-semibold',
        className,
      )}
    >
      {leading ? <span aria-hidden="true">{leading}</span> : null}
      {children}
      <button
        type="button"
        aria-label={removeLabel}
        disabled={disabled}
        onClick={onRemove}
        className="grid size-9 shrink-0 place-items-center rounded-full text-haze hover:bg-ink-selected hover:text-white disabled:opacity-60"
      >
        <X aria-hidden="true" className="size-4" />
      </button>
    </Badge>
  )
}
