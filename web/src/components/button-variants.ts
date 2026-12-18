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
        // White pill for third-party sign-in buttons (Google, Apple).
        light: 'bg-white text-ink hover:bg-haze hover:text-ink',
        ghost:
          'bg-transparent text-haze hover:bg-ink-selected hover:text-white',
        // For actions that can't be undone, such as deleting an account.
        destructive:
          'border border-error bg-transparent text-error-text hover:bg-error-panel hover:text-error-text',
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
