import { useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import type { FieldErrors, FieldValues, Resolver } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import type { z } from 'zod'

/**
 * Zod resolver whose error messages (i18n keys in our schemas) are translated with t(),
 * so FormField and FormErrorSummary show real sentences.
 */
export function useTranslatedResolver<TValues extends FieldValues>(
  schema: z.ZodType<TValues, TValues>,
): Resolver<TValues> {
  const { t } = useTranslation()
  return useMemo<Resolver<TValues>>(() => {
    const base = zodResolver(schema) as Resolver<TValues>
    const translate = (errors: FieldErrors<TValues>) => {
      for (const error of Object.values(errors)) {
        const e = error as { message?: unknown } | undefined
        if (typeof e?.message === 'string') e.message = t(e.message)
      }
      return errors
    }
    return async (values, context, options) => {
      const result = await base(values, context, options)
      translate(result.errors)
      return result
    }
  }, [schema, t])
}
