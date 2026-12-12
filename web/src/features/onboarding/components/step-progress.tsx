import { Check } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { cn } from '@/lib/utils'

export type OnboardingStep = { id: string; label: string }

type StepProgressProps = {
  steps: readonly OnboardingStep[]
  /** 1-based number of the step the person is on. */
  currentStep: number
  className?: string
}

/**
 * The onboarding steps as an ordered list. Wide screens show every step; narrow screens show
 * only "Step 1 of 4: Your account". Shared by all onboarding steps.
 */
export function StepProgress({
  steps,
  currentStep,
  className,
}: StepProgressProps) {
  const { t } = useTranslation()
  const current = steps[currentStep - 1]

  return (
    <nav aria-label={t('onboarding.steps.label')} className={className}>
      <p className="text-sm font-medium text-white md:hidden">
        {t('onboarding.steps.current', {
          current: currentStep,
          total: steps.length,
          name: current?.label,
        })}
      </p>
      <ol className="hidden items-center gap-3 md:flex">
        {steps.map((step, index) => {
          const number = index + 1
          const state =
            number < currentStep
              ? 'done'
              : number === currentStep
                ? 'current'
                : 'todo'
          return (
            <li
              key={step.id}
              aria-current={state === 'current' ? 'step' : undefined}
              className="flex items-center gap-3 text-sm"
            >
              <span
                className={cn(
                  'grid size-6 shrink-0 place-items-center rounded-full border text-xs font-semibold',
                  state === 'current' && 'border-marigold bg-marigold text-ink',
                  state === 'done' && 'border-lagoon bg-lagoon text-white',
                  state === 'todo' && 'border-control text-haze',
                )}
              >
                {state === 'done' ? (
                  <>
                    <Check aria-hidden="true" className="size-3.5" />
                    <span className="sr-only">
                      {t('onboarding.steps.done')}
                    </span>
                  </>
                ) : (
                  number
                )}
              </span>
              <span
                className={cn(
                  state === 'current' ? 'font-medium text-white' : 'text-haze',
                )}
              >
                {step.label}
              </span>
              {number < steps.length ? (
                <span
                  aria-hidden="true"
                  className="h-px w-6 bg-line-strong lg:w-10"
                />
              ) : null}
            </li>
          )
        })}
      </ol>
    </nav>
  )
}
