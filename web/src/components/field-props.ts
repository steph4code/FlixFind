import type { FieldPath, FieldValues } from 'react-hook-form'
import type { FieldControlProps, FormFieldBaseProps } from '@/components/field'

/**
 * The props that link a control to its label, hint and error. Spread them on the control:
 * `<Input {...field} {...controlProps(control)} />`. Used by the typed field wrappers (InputField...).
 */
export function controlProps({
  id,
  'aria-invalid': ariaInvalid,
  'aria-describedby': ariaDescribedby,
}: FieldControlProps) {
  return {
    id,
    'aria-invalid': ariaInvalid,
    'aria-describedby': ariaDescribedby,
  }
}

/** Pulls the props FormField supplies out of a wrapper's own props, so the rest go to the control. */
export function splitFieldProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
  TRest extends object,
>({
  control,
  name,
  label,
  optionalText,
  description,
  className,
  ...rest
}: FormFieldBaseProps<TValues, TName> & TRest) {
  return {
    fieldProps: { control, name, label, optionalText, description, className },
    rest: rest as unknown as TRest,
  }
}
