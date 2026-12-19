import { Check } from 'lucide-react'
import {
  ToggleGroup as ToggleGroupPrimitive,
  ToggleGroupItem as ToggleGroupItemPrimitive,
} from '@/components/shadcn/toggle-group'
import { cn } from '@/lib/utils'

export type ToggleGroupOption<T extends string> = {
  value: T
  label: string
  /** Subtitle under the label. Only the "tile" variant shows it. */
  description?: string
}

type CommonProps<T extends string> = {
  options: readonly ToggleGroupOption<T>[]
  /**
   * "chip": wrapping pill chips with a tick. "pill": the same chips without the tick.
   * "segmented": one bordered track, marigold selected segment.
   * "tile": a responsive grid of bordered tiles, label over description, round check on the right.
   */
  variant?: 'chip' | 'pill' | 'segmented' | 'tile'
  /** "compact": tighter chips for long lists. Only "chip" and "pill" use it; the height stays at the touch size. */
  size?: 'default' | 'compact'
  disabled?: boolean
  className?: string
  'aria-label'?: string
  'aria-labelledby'?: string
  'aria-describedby'?: string
}

type MultipleProps<T extends string> = CommonProps<T> & {
  type: 'multiple'
  value: T[]
  onValueChange: (value: T[]) => void
}

type SingleProps<T extends string> = CommonProps<T> & {
  type: 'single'
  value: T
  /** Called only with a real option: clicking the selected one again does not clear it. */
  onValueChange: (value: T) => void
}

export type ToggleGroupProps<T extends string> =
  MultipleProps<T> | SingleProps<T>

const chipItemStyles = cn(
  'group/chip h-touch gap-2 rounded-full border-[1.5px] border-control bg-transparent px-4 text-[15px] text-white',
  'not-data-[state=on]:hover:bg-ink-selected not-data-[state=on]:hover:text-white',
  'data-[state=on]:border-marigold data-[state=on]:bg-marigold data-[state=on]:font-medium data-[state=on]:text-ink',
  'data-[state=on]:hover:bg-marigold data-[state=on]:hover:text-ink',
)

const itemStyles = {
  chip: chipItemStyles,
  pill: chipItemStyles,
  segmented: cn(
    'h-touch flex-1 rounded-full bg-transparent px-3 text-sm text-white',
    'not-data-[state=on]:hover:bg-ink-selected not-data-[state=on]:hover:text-white',
    'data-[state=on]:bg-marigold data-[state=on]:font-medium data-[state=on]:text-ink',
    'data-[state=on]:hover:bg-marigold data-[state=on]:hover:text-ink',
  ),
  // min-h (not h) and whitespace-normal so long names and descriptions wrap and the tile grows.
  tile: cn(
    'group/tile h-auto min-h-touch w-full justify-between gap-3 rounded-card border-[1.5px] border-line-strong bg-transparent px-5 py-3 text-left text-base whitespace-normal text-white',
    'not-data-[state=on]:hover:bg-ink-selected not-data-[state=on]:hover:text-white',
    'data-[state=on]:border-marigold data-[state=on]:bg-ink-selected data-[state=on]:text-white',
    'data-[state=on]:hover:bg-ink-selected data-[state=on]:hover:text-white',
  ),
}

const groupStyles = {
  chip: 'w-full flex-wrap',
  pill: 'w-full flex-wrap',
  segmented: 'w-full gap-1 rounded-full border border-line-strong p-1',
  // Later `grid` wins over the shadcn root's `flex w-fit` (tailwind-merge). The gap comes from `spacing`.
  tile: 'grid w-full grid-cols-1 sm:grid-cols-2 lg:grid-cols-3',
}

const spacings = { chip: 2, pill: 2, segmented: 1, tile: 3 } as const

export function ToggleGroup<T extends string>(props: ToggleGroupProps<T>) {
  const {
    options,
    variant = 'chip',
    size = 'default',
    className,
    disabled,
  } = props
  const compact =
    size === 'compact' && (variant === 'chip' || variant === 'pill')
  const aria = {
    'aria-label': props['aria-label'],
    'aria-labelledby': props['aria-labelledby'],
    'aria-describedby': props['aria-describedby'],
  }
  const groupClassName = cn(groupStyles[variant], className)
  const spacing = compact ? 1.5 : spacings[variant]

  const items = options.map((option) => (
    <ToggleGroupItemPrimitive
      key={option.value}
      value={option.value}
      className={cn(itemStyles[variant], compact && 'px-3 text-sm')}
    >
      {variant === 'chip' ? (
        <span
          aria-hidden="true"
          className="grid size-4 shrink-0 place-items-center rounded-full border-[1.5px] border-haze group-data-[state=on]/chip:border-ink group-data-[state=on]/chip:bg-ink"
        >
          <Check className="size-3 text-marigold group-data-[state=off]/chip:hidden" />
        </span>
      ) : null}
      {variant === 'tile' ? (
        <>
          <span className="flex min-w-0 flex-col">
            <span className="font-semibold">{option.label}</span>
            {option.description ? (
              <span className="text-sm font-normal text-haze">
                {option.description}
              </span>
            ) : null}
          </span>
          <span
            aria-hidden="true"
            className="grid size-7 shrink-0 place-items-center rounded-full border-[1.5px] border-line-strong group-data-[state=on]/tile:border-marigold group-data-[state=on]/tile:bg-marigold"
          >
            <Check className="size-4 text-ink group-data-[state=off]/tile:hidden" />
          </span>
        </>
      ) : (
        option.label
      )}
    </ToggleGroupItemPrimitive>
  ))

  // Radix reports plain strings. The casts below are the one place we narrow them back to T.
  if (props.type === 'multiple') {
    return (
      <ToggleGroupPrimitive
        type="multiple"
        value={props.value}
        onValueChange={(next) => props.onValueChange(next as T[])}
        disabled={disabled}
        spacing={spacing}
        className={groupClassName}
        {...aria}
      >
        {items}
      </ToggleGroupPrimitive>
    )
  }

  return (
    <ToggleGroupPrimitive
      type="single"
      value={props.value}
      onValueChange={(next) => {
        if (next) props.onValueChange(next as T)
      }}
      disabled={disabled}
      spacing={spacing}
      className={groupClassName}
      {...aria}
    >
      {items}
    </ToggleGroupPrimitive>
  )
}
