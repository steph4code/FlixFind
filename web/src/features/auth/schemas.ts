import { z } from 'zod'

export const PASSWORD_MIN_LENGTH = 8

export const signUpSchema = z.object({
  email: z.email('auth.errors.emailInvalid'),
  password: z.string().min(PASSWORD_MIN_LENGTH, 'auth.errors.passwordTooShort'),
})

export type SignUpValues = z.infer<typeof signUpSchema>

export const CONFIRM_CODE_LENGTH = 6

export const confirmCodeSchema = z.object({
  code: z
    .string()
    .regex(
      new RegExp(`^\\d{${CONFIRM_CODE_LENGTH}}$`),
      'auth.errors.codeInvalid',
    ),
})

export type ConfirmCodeValues = z.infer<typeof confirmCodeSchema>
