import type { ComponentProps } from 'react'
import type { FieldPath, FieldValues } from 'react-hook-form'
import { FormField, type FormFieldBaseProps } from '@/components/field'
import { controlProps, splitFieldProps } from '@/components/field-props'
import { Input } from '@/components/input'
import { PasswordInput } from '@/components/password-input'

type ControlProps = Omit<
  ComponentProps<typeof Input>,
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
  /** Classes for the input. The field's own `className` styles the wrapper. */
  controlClassName?: string
}

type InputFieldProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
> = FormFieldBaseProps<TValues, TName> & ControlProps

/**
 * A text field with its label, hint and error, wired to React Hook Form. Pass `type="password"` for
 * the show/hide password field. Any other Input prop (`autoComplete`, `inputMode`...) goes to the input.
 */
export function InputField<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
>(props: InputFieldProps<TValues, TName>) {
  const { fieldProps, rest } = splitFieldProps<TValues, TName, ControlProps>(
    props,
  )
  const { type, controlClassName, ...inputProps } = rest

  return (
    <FormField {...fieldProps}>
      {({ field, control }) => {
        const shared = {
          ...inputProps,
          className: controlClassName,
          ...field,
          value: field.value ?? '',
          ...controlProps(control),
        }
        // PasswordInput owns `type` (it flips between password and text), so it never gets ours.
        return type === 'password' ? (
          <PasswordInput {...shared} />
        ) : (
          <Input type={type} {...shared} />
        )
      }}
    </FormField>
  )
}
