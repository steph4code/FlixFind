import type { FieldPath, FieldPathValue, FieldValues } from 'react-hook-form'
import { FormField, type FormFieldBaseProps } from '@/components/field'
import { controlProps, splitFieldProps } from '@/components/field-props'
import { Select, type SelectOption } from '@/components/select'

type SelectFieldProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
> = FormFieldBaseProps<TValues, TName> & {
  options: readonly SelectOption<FieldPathValue<TValues, TName> & string>[]
  /** Shown while nothing is picked. Already translated. */
  placeholder?: string
  disabled?: boolean
  /** Also called with the picked value, after the form value is set. */
  onValueChange?: (value: FieldPathValue<TValues, TName> & string) => void
  /** Classes for the select. The field's own `className` styles the wrapper. */
  controlClassName?: string
}

/** A select with its label, hint and error, wired to React Hook Form. Use `fallback` while options load. */
export function SelectField<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
>(props: SelectFieldProps<TValues, TName>) {
  type Value = FieldPathValue<TValues, TName> & string
  const { fieldProps, rest } = splitFieldProps<
    TValues,
    TName,
    Omit<
      SelectFieldProps<TValues, TName>,
      keyof FormFieldBaseProps<TValues, TName>
    >
  >(props)
  const { options, placeholder, disabled, onValueChange, controlClassName } =
    rest

  return (
    <FormField {...fieldProps}>
      {({ field, control }) => (
        <Select<Value>
          options={options}
          value={field.value || undefined}
          onValueChange={(next) => {
            field.onChange(next)
            onValueChange?.(next)
          }}
          placeholder={placeholder}
          disabled={disabled}
          className={controlClassName}
          {...controlProps(control)}
        />
      )}
    </FormField>
  )
}
