import { useId, type ReactNode } from 'react'
import {
  Controller,
  type Control,
  type ControllerRenderProps,
  type FieldErrors,
  type FieldPath,
  type FieldValues,
} from 'react-hook-form'
import {
  Field as FieldPrimitive,
  FieldError,
  FieldDescription,
} from '@/components/shadcn/field'
import { fieldId } from '@/components/field-id'
import { FormAlert } from '@/components/form-alert'
import { Label } from '@/components/label'
import { cn } from '@/lib/utils'

/** Props to spread on the control (input, textarea...) so it is labelled and linked to hint and error. */
export type FieldControlProps = {
  id: string
  'aria-invalid': boolean
  'aria-describedby': string | undefined
  /** For groups (ToggleGroup, RadioGroup) that have no single input: use as aria-labelledby. */
  labelId: string
}

/** What every form field takes: which form field it is and the text around the control. */
export type FormFieldBaseProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
> = {
  control: Control<TValues>
  name: TName
  label: ReactNode
  /** Muted text after the label, for example "(optional)". */
  optionalText?: ReactNode
  /** Helper text under the control. */
  description?: ReactNode
  /** Styles the field wrapper. Wrappers take `controlClassName` for the control itself. */
  className?: string
  /** Shown in place of the control while it can't be used (loading, load error). Label, hint and error stay. */
  fallback?: ReactNode
}

type FormFieldProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
> = FormFieldBaseProps<TValues, TName> & {
  children: (args: {
    field: ControllerRenderProps<TValues, TName>
    control: FieldControlProps
  }) => ReactNode
}

export function FormField<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
>({
  control,
  name,
  label,
  optionalText,
  description,
  className,
  fallback,
  children,
}: FormFieldProps<TValues, TName>) {
  const uid = useId()
  const id = fieldId(name)
  const labelId = `${uid}-label`
  const descriptionId = `${uid}-description`
  const errorId = `${uid}-error`

  return (
    <Controller
      control={control}
      name={name}
      render={({ field, fieldState }) => {
        const message = fieldState.error?.message
        const describedBy =
          [description ? descriptionId : null, message ? errorId : null]
            .filter(Boolean)
            .join(' ') || undefined

        return (
          <FieldPrimitive
            className={cn('gap-2', className)}
            data-invalid={fieldState.invalid}
          >
            <Label id={labelId} htmlFor={id} optionalText={optionalText}>
              {label}
            </Label>
            {fallback ??
              children({
                field,
                control: {
                  id,
                  'aria-invalid': fieldState.invalid,
                  'aria-describedby': describedBy,
                  labelId,
                },
              })}
            {description ? (
              <FieldDescription
                id={descriptionId}
                className="text-sm text-haze"
              >
                {description}
              </FieldDescription>
            ) : null}
            {message ? (
              <FieldError id={errorId} className="text-error-text">
                {message}
              </FieldError>
            ) : null}
          </FieldPrimitive>
        )
      }}
    />
  )
}

type FormErrorSummaryProps = {
  errors: FieldErrors
  /** Heading, already translated. For example "Fix these before you continue". */
  title: string
  className?: string
}

/** Panel that lists every field error with a link to the field. Renders nothing when there are none. */
export function FormErrorSummary({
  errors,
  title,
  className,
}: FormErrorSummaryProps) {
  const items = Object.entries(errors).flatMap(([name, error]) =>
    typeof error?.message === 'string'
      ? [{ name, message: error.message }]
      : [],
  )
  if (items.length === 0) return null

  return (
    <FormAlert className={className}>
      <p className="font-medium">{title}</p>
      <ul className="mt-2 list-disc pl-5">
        {items.map((item) => (
          <li key={item.name}>
            <a
              href={`#${fieldId(item.name)}`}
              className="text-error-text underline"
            >
              {item.message}
            </a>
          </li>
        ))}
      </ul>
    </FormAlert>
  )
}
