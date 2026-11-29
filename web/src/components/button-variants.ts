import { cva, type VariantProps } from 'class-variance-authority'

/** FlixFind button look. Used by Button and by Link when it should look like a button. */
export const buttonVariants = cva(
  'inline-flex items-center justify-center gap-2 rounded-full font-medium no-underline',
  {
    variants: {
      variant: {
        primary: 'bg-marigold text-ink hover:bg-marigold-hover hover:text-ink',
        secondary:
          'border border-line-strong bg-transparent text-white hover:bg-ink-selected hover:text-white',
        ghost:
          'bg-transparent text-haze hover:bg-ink-selected hover:text-white',
      },
      size: {
        default: 'h-touch px-5 text-base',
        // Header buttons are pills like the others and keep the 44px touch height.
        header: 'h-touch px-4 text-sm',
        cta: 'h-cta px-6 text-base',
      },
      fullWidth: {
        true: 'w-full',
        false: '',
      },
    },
    defaultVariants: {
      variant: 'primary',
      size: 'default',
      fullWidth: false,
    },
  },
)

export type ButtonVariantProps = VariantProps<typeof buttonVariants>
