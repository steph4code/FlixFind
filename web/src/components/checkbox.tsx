import { useId, type ReactNode } from 'react'
import { Checkbox as CheckboxPrimitive } from '@/components/shadcn/checkbox'
import { cn } from '@/lib/utils'

type CheckboxProps = {
  /** "tile": a full-width bordered pill. "inline": just the box and its label, for filter bars. */
  variant?: 'tile' | 'inline'
  /** Already translated. It is the control's name, so keep it short and say what ticking does. */
  label: ReactNode
  checked: boolean
  onCheckedChange: (checked: boolean) => void
  disabled?: boolean
  className?: string
}

const labelStyles = {
  tile: cn(
    'flex min-h-touch w-full cursor-pointer items-center justify-center gap-3 rounded-full border-[1.5px] border-line-strong px-4 text-[15px] text-white',
    'hover:bg-ink-selected has-data-[state=checked]:bg-ink-selected',
  ),
  inline:
    'inline-flex min-h-touch cursor-pointer items-center gap-2 text-[15px] text-white',
}

/**
 * A tick box with its label, a single tap target (at least 44px tall). The whole label is clickable, so tapping
 * the words ticks it too. The "tile" variant draws it as a bordered pill; "inline" has no border.
 */
export function Checkbox({
  variant = 'tile',
  label,
  checked,
  onCheckedChange,
  disabled,
  className,
}: CheckboxProps) {
  const id = useId()
  return (
    <label
      htmlFor={id}
      className={cn(
        labelStyles[variant],
        'has-disabled:cursor-not-allowed has-disabled:opacity-60',
        className,
      )}
    >
      <CheckboxPrimitive
        id={id}
        checked={checked}
        disabled={disabled}
        onCheckedChange={(next) => onCheckedChange(next === true)}
        className="size-5 rounded-md border-[1.5px] border-control bg-transparent data-[state=checked]:border-marigold data-[state=checked]:bg-marigold data-[state=checked]:text-ink"
      />
      {label}
    </label>
  )
}
