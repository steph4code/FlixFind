import type { LucideIcon } from 'lucide-react'
import { ToggleGroup, ToggleGroupItem } from '@/components/shadcn/toggle-group'
import { Tooltip } from '@/components/tooltip'
import { cn } from '@/lib/utils'

export type RatingOption<T extends string> = {
  value: T
  /** Already translated. Read out as the button's name; it is not shown on the button. */
  label: string
  icon: LucideIcon
  /** A short hint shown on hover and keyboard focus, already translated, for example "Like". */
  tooltip?: string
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
  /** "fill" stretches the buttons across the row; "icon" keeps each one a 44px circle with no caption, for tight spaces. */
  size?: 'fill' | 'icon'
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
  size = 'fill',
  className,
}: RatingButtonsProps<T>) {
  const isIcon = size === 'icon'
  return (
    <div
      className={cn(
        'flex flex-col gap-1.5',
        isIcon ? 'items-start' : 'items-center',
        className,
      )}
    >
      <ToggleGroup
        type="single"
        value={value ?? ''}
        onValueChange={(next) => onValueChange(next ? (next as T) : null)}
        disabled={disabled}
        spacing={2}
        aria-label={ariaLabel}
        className={isIcon ? 'w-auto' : 'w-full'}
      >
        {options.map(({ value: optionValue, label, icon: Icon, tooltip }) => {
          const item = (
            <ToggleGroupItem
              key={optionValue}
              value={optionValue}
              aria-label={label}
              className={cn(
                'h-touch rounded-full border-[1.5px] border-line-strong bg-transparent text-white hover:bg-ink-selected hover:text-white data-[state=on]:border-marigold data-[state=on]:bg-marigold data-[state=on]:text-ink data-[state=on]:hover:bg-marigold data-[state=on]:hover:text-ink',
                isIcon ? 'w-touch min-w-touch px-0' : 'flex-1',
              )}
            >
              <Icon aria-hidden="true" className="size-5" />
            </ToggleGroupItem>
          )
          return tooltip ? (
            <Tooltip key={optionValue} content={tooltip}>
              {item}
            </Tooltip>
          ) : (
            item
          )
        })}
      </ToggleGroup>
      {isIcon ? null : (
        <p aria-live="polite" className="min-h-5 text-center text-sm text-haze">
          {caption}
        </p>
      )}
    </div>
  )
}
