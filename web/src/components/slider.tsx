import { useEffect, useRef } from 'react'
import { Slider as SliderPrimitive } from '@/components/shadcn/slider'
import { cn } from '@/lib/utils'

export type SliderOption<T extends string> = {
  value: T
  /** Shown as the current value and at the ends of the track, such as "7.0+" or "Any". */
  label: string
  /** Read by screen readers as the value, such as "7 and up". Falls back to `label`. */
  valueText?: string
}

type SliderProps<T extends string> = {
  /** The steps from low to high. The thumb moves one step per arrow key. */
  options: readonly SliderOption<T>[]
  value: T
  onValueChange: (value: T) => void
  disabled?: boolean
  id?: string
  className?: string
  'aria-label'?: string
  'aria-labelledby'?: string
  'aria-describedby'?: string
}

/**
 * A slider over a list of named steps (not raw numbers), so "Any" can sit at the low end and the
 * values follow what the API offers. It shows the current value in marigold above the track.
 */
export function Slider<T extends string>({
  options,
  value,
  onValueChange,
  disabled,
  id,
  className,
  'aria-label': ariaLabel,
  'aria-labelledby': ariaLabelledby,
  'aria-describedby': ariaDescribedby,
}: SliderProps<T>) {
  const rootRef = useRef<HTMLDivElement>(null)
  const index = Math.max(
    0,
    options.findIndex((option) => option.value === value),
  )
  const current = options[index]

  // The shadcn slider doesn't pass names or a spoken value on to the thumb, so set them on it here.
  const valueText = current?.valueText ?? current?.label
  useEffect(() => {
    const thumb = rootRef.current?.querySelector<HTMLElement>('[role="slider"]')
    if (!thumb) return
    const attributes = {
      id,
      'aria-label': ariaLabel,
      'aria-labelledby': ariaLabelledby,
      'aria-describedby': ariaDescribedby,
      'aria-valuetext': valueText,
    }
    for (const [name, attribute] of Object.entries(attributes)) {
      if (attribute) thumb.setAttribute(name, attribute)
      else thumb.removeAttribute(name)
    }
  }, [id, ariaLabel, ariaLabelledby, ariaDescribedby, valueText])

  if (!current) return null
  const first = options[0]
  const last = options[options.length - 1]

  return (
    <div ref={rootRef} className={cn('flex flex-col gap-1', className)}>
      <p aria-hidden="true" className="text-lg font-bold text-marigold">
        {current.label}
      </p>
      <SliderPrimitive
        min={0}
        max={options.length - 1}
        step={1}
        value={[index]}
        disabled={disabled}
        onValueChange={([next]) => {
          const option = options[next]
          if (option) onValueChange(option.value)
        }}
        className={cn(
          'h-touch',
          '[&_[data-slot=slider-track]]:h-2 [&_[data-slot=slider-track]]:bg-track',
          '[&_[data-slot=slider-range]]:bg-marigold',
          '[&_[data-slot=slider-thumb]]:size-6 [&_[data-slot=slider-thumb]]:border-2 [&_[data-slot=slider-thumb]]:border-marigold [&_[data-slot=slider-thumb]]:bg-white',
          // The shadcn thumb hides its outline; keep the focus ring visible (WCAG 2.2).
          '[&_[data-slot=slider-thumb]]:focus-visible:outline-3 [&_[data-slot=slider-thumb]]:focus-visible:outline-solid [&_[data-slot=slider-thumb]]:focus-visible:outline-offset-2 [&_[data-slot=slider-thumb]]:focus-visible:outline-marigold',
        )}
      />
      <div
        aria-hidden="true"
        className="flex justify-between text-sm text-haze"
      >
        <span>{first?.label}</span>
        <span>{last?.label}</span>
      </div>
    </div>
  )
}
