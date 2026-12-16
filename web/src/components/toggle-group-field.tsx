import type { FieldPath, FieldValues } from 'react-hook-form'
import { FormField, type FormFieldBaseProps } from '@/components/field'
import { ToggleGroup, type ToggleGroupOption } from '@/components/toggle-group'

type CommonProps<T extends string> = {
  options: readonly ToggleGroupOption<T>[]
  variant?: 'chip' | 'segmented' | 'tile'
  disabled?: boolean
  /** Classes for the group, for example `sm:w-fit`. The field's own `className` styles the wrapper. */
  groupClassName?: string
}

type SingleProps<T extends string> = CommonProps<T> & { type: 'single' }
type MultipleProps<T extends string> = CommonProps<T> & { type: 'multiple' }

type ToggleGroupFieldProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
  T extends string,
> = FormFieldBaseProps<TValues, TName> & (SingleProps<T> | MultipleProps<T>)

/**
 * A group of toggles with its label, hint and error, wired to React Hook Form. The group is named by
 * the field's label. `type="multiple"` holds an array of values, `type="single"` holds one value.
 */
export function ToggleGroupField<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
  T extends string = string,
>({
  control,
  name,
  label,
  optionalText,
  description,
  className,
  groupClassName,
  ...group
}: ToggleGroupFieldProps<TValues, TName, T>) {
  return (
    <FormField
      control={control}
      name={name}
      label={label}
      optionalText={optionalText}
      description={description}
      className={className}
    >
      {({ field, control: aria }) => {
        const common = {
          options: group.options,
          variant: group.variant,
          disabled: group.disabled,
          className: groupClassName,
          'aria-labelledby': aria.labelId,
        }
        // The form value for this field is made of `options` values, so narrowing it to T is safe.
        return group.type === 'multiple' ? (
          <ToggleGroup<T>
            {...common}
            type="multiple"
            value={field.value as T[]}
            onValueChange={field.onChange}
          />
        ) : (
          <ToggleGroup<T>
            {...common}
            type="single"
            value={field.value as T}
            onValueChange={field.onChange}
          />
        )
      }}
    </FormField>
  )
}
