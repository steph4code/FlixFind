import type { ComponentProps } from 'react'
import {
  RadioGroup as RadioGroupPrimitive,
  RadioGroupItem as RadioGroupItemPrimitive,
} from '@/components/shadcn/radio-group'
import { cn } from '@/lib/utils'

export function RadioGroup(props: ComponentProps<typeof RadioGroupPrimitive>) {
  return <RadioGroupPrimitive {...props} />
}

/** The radio itself is 20px; the invisible ::after grows its tap area to 44px. */
export function RadioGroupItem({
  className,
  ...props
}: ComponentProps<typeof RadioGroupItemPrimitive>) {
  return (
    <RadioGroupItemPrimitive
      className={cn(
        'relative size-5 border-[1.5px] border-control bg-transparent shadow-none',
        'after:absolute after:-inset-3 after:content-[""]',
        'data-[state=checked]:border-marigold aria-invalid:border-error aria-invalid:ring-0',
        className,
      )}
      {...props}
    />
  )
}
