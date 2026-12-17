import type { ReactNode } from 'react'
import { Toggle as TogglePrimitive } from '@/components/shadcn/toggle'
import { cn } from '@/lib/utils'

type ToggleProps = {
  /** Already translated. */
  children: ReactNode
  pressed: boolean
  onPressedChange: (pressed: boolean) => void
  disabled?: boolean
  className?: string
}

/** A text button that stays pressed (`aria-pressed`). Quiet until pressed, then it gets a bordered, raised tile. */
export function Toggle({
  children,
  pressed,
  onPressedChange,
  disabled,
  className,
}: ToggleProps) {
  return (
    <TogglePrimitive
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
