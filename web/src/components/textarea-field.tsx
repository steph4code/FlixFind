import type { ComponentProps } from 'react'
import type { FieldPath, FieldValues } from 'react-hook-form'
import { FormField, type FormFieldBaseProps } from '@/components/field'
import { controlProps, splitFieldProps } from '@/components/field-props'
import { Textarea } from '@/components/textarea'

type ControlProps = Omit<
  ComponentProps<typeof Textarea>,
  | 'name'
  | 'value'
  | 'defaultValue'
  | 'onChange'
  | 'onBlur'
  | 'ref'
  | 'id'
  | 'aria-invalid'
  | 'aria-describedby'
  | 'className'
> & {
  /** Classes for the textarea. The field's own `className` styles the wrapper. */
  controlClassName?: string
}

type TextareaFieldProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
> = FormFieldBaseProps<TValues, TName> & ControlProps

/** A multi-line text field with its label, hint and error, wired to React Hook Form. */
export function TextareaField<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
>(props: TextareaFieldProps<TValues, TName>) {
  const { fieldProps, rest } = splitFieldProps<TValues, TName, ControlProps>(
    props,
  )
  const { controlClassName, ...textareaProps } = rest

  return (
    <FormField {...fieldProps}>
      {({ field, control }) => (
        <Textarea
          {...textareaProps}
          className={controlClassName}
          {...field}
          value={field.value ?? ''}
          {...controlProps(control)}
        />
      )}
    </FormField>
  )
}
