import {
  Select as SelectPrimitive,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/shadcn/select'
import { cn } from '@/lib/utils'

export type SelectOption<T extends string> = { value: T; label: string }

type SelectProps<T extends string> = {
  /** "field" fills its container like an input. "pill" is a compact rounded trigger for filter bars. */
  variant?: 'field' | 'pill'
  options: readonly SelectOption<T>[]
  value?: T
  onValueChange: (value: T) => void
  /** Shown while nothing is picked. Already translated. */
  placeholder?: string
  disabled?: boolean
  /** From FormField's `control`, so the field's label points at the trigger. */
  id?: string
  className?: string
  'aria-invalid'?: boolean
  'aria-describedby'?: string
  'aria-labelledby'?: string
}

/** A plain select (not a combobox), so Radix type-ahead works even with a long list such as countries. */
const triggerStyles = {
  field: cn(
    'w-full rounded-field border-[1.5px] border-control bg-ink-deep px-4 text-base text-white shadow-none',
    'data-[size=default]:h-cta',
  ),
  pill: cn(
    'w-fit rounded-full border-[1.5px] border-control bg-transparent px-4 text-[15px] text-white shadow-none',
    'data-[size=default]:h-touch',
  ),
}

export function Select<T extends string>({
  variant = 'field',
  options,
  value,
  onValueChange,
  placeholder,
  disabled,
  id,
  className,
  'aria-invalid': ariaInvalid,
  'aria-describedby': ariaDescribedby,
  'aria-labelledby': ariaLabelledby,
}: SelectProps<T>) {
  return (
    <SelectPrimitive
      value={value}
      // Radix reports plain strings; values only ever come from `options`, so narrowing back to T is safe.
      onValueChange={(next) => onValueChange(next as T)}
      disabled={disabled}
    >
      <SelectTrigger
        id={id}
        aria-invalid={ariaInvalid}
        aria-describedby={ariaDescribedby}
        aria-labelledby={ariaLabelledby}
        className={cn(
          triggerStyles[variant],
          'data-[placeholder]:text-haze',
          'aria-invalid:border-error aria-invalid:ring-0',
          className,
        )}
      >
        <SelectValue placeholder={placeholder} />
      </SelectTrigger>
      <SelectContent className="rounded-field border-line bg-ink-raised text-white">
        {options.map((option) => (
          <SelectItem
            key={option.value}
            value={option.value}
            className="min-h-touch rounded-lg text-base focus:bg-ink-selected focus:text-white"
          >
            {option.label}
          </SelectItem>
        ))}
      </SelectContent>
    </SelectPrimitive>
  )
}
