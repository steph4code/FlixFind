import type { FieldPath, FieldPathValue, FieldValues } from 'react-hook-form'
import { FormField, type FormFieldBaseProps } from '@/components/field'
import { splitFieldProps } from '@/components/field-props'
import { ToggleGroup, type ToggleGroupOption } from '@/components/toggle-group'

type CommonProps = {
  variant?: 'chip' | 'segmented' | 'tile'
  disabled?: boolean
  /** Classes for the group, for example `sm:w-fit`. The field's own `className` styles the wrapper. */
  controlClassName?: string
}

/** The option value type, taken from the form field: the value itself, or an array's element type. */
type SingleValue<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
> =
  FieldPathValue<TValues, TName> extends string
    ? FieldPathValue<TValues, TName>
    : never
type MultipleValue<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
> =
  FieldPathValue<TValues, TName> extends readonly (infer E)[]
    ? E extends string
      ? E
      : never
    : never

type ToggleGroupFieldProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
> = FormFieldBaseProps<TValues, TName> &
  CommonProps &
  (
    | {
        type: 'single'
        options: readonly ToggleGroupOption<SingleValue<TValues, TName>>[]
      }
    | {
        type: 'multiple'
        options: readonly ToggleGroupOption<MultipleValue<TValues, TName>>[]
      }
  )

/**
 * A group of toggles with its label, hint and error, wired to React Hook Form. The group is named by
 * the field's label. `type="multiple"` needs an array field, `type="single"` a string field.
 */
export function ToggleGroupField<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
>(props: ToggleGroupFieldProps<TValues, TName>) {
  const { fieldProps, rest } = splitFieldProps<
    TValues,
    TName,
    Omit<
      ToggleGroupFieldProps<TValues, TName>,
      keyof FormFieldBaseProps<TValues, TName>
    >
  >(props)

  return (
    <FormField {...fieldProps}>
      {({ field, control }) => {
        const common = {
          variant: rest.variant,
          disabled: rest.disabled,
          className: rest.controlClassName,
          'aria-labelledby': control.labelId,
        }
        // `rest.type` ties `options` to the form value's type, so `field.value` matches the options.
        return rest.type === 'multiple' ? (
          <ToggleGroup<MultipleValue<TValues, TName>>
            {...common}
            type="multiple"
            options={rest.options}
            value={field.value}
            onValueChange={field.onChange}
          />
        ) : (
          <ToggleGroup<SingleValue<TValues, TName>>
            {...common}
            type="single"
            options={rest.options}
            value={field.value}
            onValueChange={field.onChange}
          />
        )
      }}
    </FormField>
  )
}
