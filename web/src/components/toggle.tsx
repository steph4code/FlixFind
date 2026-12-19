import type { ComponentProps, ReactNode } from 'react'
import { Toggle as TogglePrimitive } from '@/components/shadcn/toggle'
import { cn } from '@/lib/utils'

type ToggleProps = {
  /** Already translated. An icon works too, as long as `aria-label` names the button. */
  children: ReactNode
  /** Already translated. Needed when `children` is only an icon. */
  'aria-label'?: string
  pressed: boolean
  onPressedChange: (pressed: boolean) => void
  disabled?: boolean
  className?: string
} & Omit<
  ComponentProps<typeof TogglePrimitive>,
  'variant' | 'size' | 'defaultPressed' | 'asChild'
>
// The rest is passed through so a Tooltip (or any Radix `asChild` trigger) can attach its handlers and ref.

/** A text button that stays pressed (`aria-pressed`). Quiet until pressed, then it gets a bordered, raised tile. */
export function Toggle({
  children,
  'aria-label': ariaLabel,
  pressed,
  onPressedChange,
  disabled,
  className,
  ...rest
}: ToggleProps) {
  return (
    <TogglePrimitive
      {...rest}
      aria-label={ariaLabel}
      pressed={pressed}
      onPressedChange={onPressedChange}
      disabled={disabled}
      className={cn(
        'h-touch w-full rounded-full border-[1.5px] border-transparent bg-transparent px-4 text-[15px] font-normal text-haze',
        'hover:bg-ink-selected hover:text-white',
        'data-[state=on]:border-line-strong data-[state=on]:bg-ink-selected data-[state=on]:font-medium data-[state=on]:text-white',
        className,
      )}
    >
      {children}
    </TogglePrimitive>
  )
}
