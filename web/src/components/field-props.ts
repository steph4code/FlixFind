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

/** Every key of FormFieldBaseProps. Adding a base prop without listing it here fails to compile. */
const FIELD_PROP_KEYS = [
  'control',
  'name',
  'label',
  'optionalText',
  'description',
  'className',
  'fallback',
] as const

// Compile-time check: this line errors if a FormFieldBaseProps key is missing from FIELD_PROP_KEYS.
type MissingFieldPropKeys = Exclude<
  keyof FormFieldBaseProps<FieldValues, string>,
  (typeof FIELD_PROP_KEYS)[number]
>
const keysAreComplete: [MissingFieldPropKeys] extends [never] ? true : never =
  true
void keysAreComplete

/** Pulls the props FormField supplies out of a wrapper's own props, so the rest go to the control. */
export function splitFieldProps<
  TValues extends FieldValues,
  TName extends FieldPath<TValues>,
  TRest extends object,
>(props: FormFieldBaseProps<TValues, TName> & TRest) {
  const fieldProps = {} as FormFieldBaseProps<TValues, TName>
  const rest: Record<string, unknown> = { ...props }
  for (const key of FIELD_PROP_KEYS) {
    // Each key is copied across as is, so its type is unchanged.
    ;(fieldProps as Record<string, unknown>)[key] = props[key]
    delete rest[key]
  }
  return { fieldProps, rest: rest as unknown as TRest }
}
