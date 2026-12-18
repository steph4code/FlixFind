import { z } from 'zod'
import { PASSWORD_MIN_LENGTH } from '../auth'

// Messages are i18n keys; useTranslatedResolver turns them into sentences.
export const changePasswordSchema = z
  .object({
    currentPassword: z
      .string()
      .min(1, 'settings.password.errors.currentRequired'),
    newPassword: z
      .string()
      .min(PASSWORD_MIN_LENGTH, 'settings.password.errors.newTooShort'),
    confirmPassword: z
      .string()
      .min(1, 'settings.password.errors.confirmRequired'),
  })
  .refine((v) => v.newPassword !== v.currentPassword, {
    path: ['newPassword'],
    message: 'settings.password.errors.sameAsCurrent',
  })
  .refine((v) => v.newPassword === v.confirmPassword, {
    path: ['confirmPassword'],
    message: 'settings.password.errors.mismatch',
  })

export type ChangePasswordValues = z.infer<typeof changePasswordSchema>
