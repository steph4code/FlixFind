import { useId, type ReactNode } from 'react'
import { Switch as SwitchPrimitive } from '@/components/shadcn/switch'
import { cn } from '@/lib/utils'

type SwitchProps = {
  /** Already translated. The switch's name, so say what turning it on does. */
  label: ReactNode
  /** Already translated helper text under the label. Linked to the switch with aria-describedby. */
  description?: ReactNode
  checked: boolean
  onCheckedChange: (checked: boolean) => void
  disabled?: boolean
  className?: string
}

/**
 * An on/off switch as a settings row: the label and helper text on the left, the switch on the right.
 * The whole row is one label, so it is a single target at least 44px tall.
 */
export function Switch({
  label,
  description,
  checked,
  onCheckedChange,
  disabled,
  className,
}: SwitchProps) {
  const id = useId()
  const descriptionId = `${id}-description`
  return (
    <div
      className={cn(
        'relative flex min-h-touch items-center justify-between gap-4 py-4',
        className,
      )}
    >
      <div className="flex flex-col gap-0.5">
        {/* The label covers the whole row, so tapping anywhere on it flips the switch. */}
        <label
          htmlFor={id}
          className="cursor-pointer text-base font-medium text-white after:absolute after:inset-0 after:content-['']"
        >
          {label}
        </label>
        {description ? (
          <p id={descriptionId} className="text-sm text-haze">
            {description}
          </p>
        ) : null}
      </div>
      <SwitchPrimitive
        id={id}
        checked={checked}
        disabled={disabled}
        onCheckedChange={onCheckedChange}
        aria-describedby={description ? descriptionId : undefined}
        className="relative z-10 h-7 w-12 shrink-0 border-0 shadow-none data-[state=checked]:bg-marigold data-[state=unchecked]:bg-control focus-visible:ring-marigold/60 [&>span]:size-6 [&>span]:bg-ink data-[state=checked]:[&>span]:translate-x-[calc(100%-2px)] data-[state=unchecked]:[&>span]:translate-x-0.5 motion-reduce:[&>span]:transition-none"
      />
    </div>
  )
}
