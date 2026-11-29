import { Check } from 'lucide-react'
import {
  ToggleGroup as ToggleGroupPrimitive,
  ToggleGroupItem as ToggleGroupItemPrimitive,
} from '@/components/shadcn/toggle-group'
import { cn } from '@/lib/utils'

export type ToggleGroupOption<T extends string> = { value: T; label: string }

type CommonProps<T extends string> = {
  options: readonly ToggleGroupOption<T>[]
  /** "chip": wrapping pill chips with a tick. "segmented": one bordered track, white selected segment. */
  variant?: 'chip' | 'segmented'
  disabled?: boolean
  className?: string
  'aria-label'?: string
  'aria-labelledby'?: string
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

const itemStyles = {
  chip: cn(
    'group/chip h-touch gap-2 rounded-full border-[1.5px] border-control bg-transparent px-4 text-[15px] text-white',
    'not-data-[state=on]:hover:bg-ink-selected not-data-[state=on]:hover:text-white',
    'data-[state=on]:border-marigold data-[state=on]:bg-marigold data-[state=on]:font-medium data-[state=on]:text-ink',
    'data-[state=on]:hover:bg-marigold data-[state=on]:hover:text-ink',
  ),
  segmented: cn(
    'h-touch flex-1 rounded-full bg-transparent px-3 text-sm text-white',
    'not-data-[state=on]:hover:bg-ink-selected not-data-[state=on]:hover:text-white',
    'data-[state=on]:bg-white data-[state=on]:font-medium data-[state=on]:text-ink',
    'data-[state=on]:hover:bg-white data-[state=on]:hover:text-ink',
  ),
}

const groupStyles = {
  chip: 'w-full flex-wrap',
  segmented: 'w-full gap-1 rounded-full border border-line-strong p-1',
}

export function ToggleGroup<T extends string>(props: ToggleGroupProps<T>) {
  const { options, variant = 'chip', className, disabled } = props
  const aria = {
    'aria-label': props['aria-label'],
    'aria-labelledby': props['aria-labelledby'],
  }
  const groupClassName = cn(groupStyles[variant], className)
  const spacing = variant === 'chip' ? 2 : 1

  const items = options.map((option) => (
    <ToggleGroupItemPrimitive
      key={option.value}
      value={option.value}
      className={itemStyles[variant]}
    >
      {variant === 'chip' ? (
        <span
          aria-hidden="true"
          className="grid size-4 shrink-0 place-items-center rounded-full border-[1.5px] border-haze group-data-[state=on]/chip:border-ink group-data-[state=on]/chip:bg-ink"
        >
          <Check className="size-3 text-marigold group-data-[state=off]/chip:hidden" />
        </span>
      ) : null}
      {option.label}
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
