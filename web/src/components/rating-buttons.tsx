import type { LucideIcon } from 'lucide-react'
import { ToggleGroup, ToggleGroupItem } from '@/components/shadcn/toggle-group'
import { cn } from '@/lib/utils'

export type RatingOption<T extends string> = {
  value: T
  /** Already translated. Read out as the button's name; it is not shown on the button. */
  label: string
  icon: LucideIcon
}

type RatingButtonsProps<T extends string> = {
  options: readonly RatingOption<T>[]
  /** The chosen option, or null when none is. */
  value: T | null
  /** Called with the new choice, or null when the chosen one is pressed again. */
  onValueChange: (value: T | null) => void
  /** Names the group, for example "What did you think of Dark?". */
  'aria-label': string
  /** A line under the buttons: the chosen label, or a prompt. Announced politely when it changes. */
  caption?: string
  disabled?: boolean
  className?: string
}

/**
 * A row of icon pills where at most one is chosen. Pressing the chosen one again clears it, unlike
 * ToggleGroup's single mode, so a person can take an answer back.
 */
export function RatingButtons<T extends string>({
  options,
  value,
  onValueChange,
  'aria-label': ariaLabel,
  caption,
  disabled,
  className,
}: RatingButtonsProps<T>) {
  return (
    <div className={cn('flex flex-col items-center gap-1.5', className)}>
      <ToggleGroup
        type="single"
        value={value ?? ''}
        onValueChange={(next) => onValueChange(next ? (next as T) : null)}
        disabled={disabled}
        spacing={2}
        aria-label={ariaLabel}
        className="w-full"
      >
        {options.map(({ value: optionValue, label, icon: Icon }) => (
          <ToggleGroupItem
            key={optionValue}
            value={optionValue}
            aria-label={label}
            className="h-touch flex-1 rounded-full border-[1.5px] border-line-strong bg-transparent text-white hover:bg-ink-selected hover:text-white data-[state=on]:border-marigold data-[state=on]:bg-marigold data-[state=on]:text-ink data-[state=on]:hover:bg-marigold data-[state=on]:hover:text-ink"
          >
            <Icon aria-hidden="true" className="size-5" />
          </ToggleGroupItem>
        ))}
      </ToggleGroup>
      <p aria-live="polite" className="min-h-5 text-center text-sm text-haze">
        {caption}
      </p>
    </div>
  )
}
