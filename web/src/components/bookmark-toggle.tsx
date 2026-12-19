import { Bookmark } from 'lucide-react'
import { Toggle } from '@/components/toggle'
import { Tooltip } from '@/components/tooltip'
import { cn } from '@/lib/utils'

type BookmarkToggleProps = {
  /** True when the title is saved. */
  pressed: boolean
  onPressedChange: (pressed: boolean) => void
  /** Already translated, for example "Save Dark to watch later". Read out as the button's name. */
  label: string
  /** A short hint shown on hover and keyboard focus, already translated, for example "Save to watch later". */
  tooltip?: string
  disabled?: boolean
  className?: string
}

/** An icon button that saves a title to watch later and stays pressed while it is saved. Marigold when on. */
export function BookmarkToggle({
  pressed,
  onPressedChange,
  label,
  tooltip,
  disabled,
  className,
}: BookmarkToggleProps) {
  const toggle = (
    <Toggle
      aria-label={label}
      pressed={pressed}
      onPressedChange={onPressedChange}
      disabled={disabled}
      className={cn(
        'size-touch w-touch shrink-0 border-line-strong px-0 text-white',
        'data-[state=on]:border-marigold data-[state=on]:bg-marigold data-[state=on]:text-ink data-[state=on]:hover:bg-marigold data-[state=on]:hover:text-ink',
        className,
      )}
    >
      <Bookmark
        aria-hidden="true"
        className={cn('size-5', pressed && 'fill-current')}
      />
    </Toggle>
  )
  return tooltip ? <Tooltip content={tooltip}>{toggle}</Tooltip> : toggle
}
