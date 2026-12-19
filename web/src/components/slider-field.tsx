import type { FieldPath, FieldPathValue, FieldValues } from 'react-hook-form'
import { FormField, type FormFieldBaseProps } from '@/components/field'
import { splitFieldProps } from '@/components/field-props'
import { Slider, type SliderOption } from '@/components/slider'

type SliderFieldProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
> = FormFieldBaseProps<TValues, TName> & {
  options: readonly SliderOption<FieldPathValue<TValues, TName> & string>[]
  disabled?: boolean
  /** Classes for the slider. The field's own `className` styles the wrapper. */
  controlClassName?: string
}

/** A slider over named steps with its label, hint and error, wired to React Hook Form. */
export function SliderField<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
>(props: SliderFieldProps<TValues, TName>) {
  type Value = FieldPathValue<TValues, TName> & string
  const { fieldProps, rest } = splitFieldProps<
    TValues,
    TName,
    Omit<
      SliderFieldProps<TValues, TName>,
      keyof FormFieldBaseProps<TValues, TName>
    >
  >(props)

  return (
    <FormField {...fieldProps}>
      {({ field, control }) => (
        <Slider<Value>
          options={rest.options}
          value={field.value}
          onValueChange={field.onChange}
          disabled={rest.disabled}
          className={rest.controlClassName}
          aria-labelledby={control.labelId}
          aria-describedby={control['aria-describedby']}
        />
      )}
    </FormField>
  )
}
