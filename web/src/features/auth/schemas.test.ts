import { describe, expect, it } from 'vitest'
import { signUpSchema } from './schemas'

describe('signUpSchema', () => {
  const validSignUp = { email: 'a@example.com', password: 'long enough' }

  it('accepts a valid email and password', () => {
    expect(signUpSchema.safeParse(validSignUp).success).toBe(true)
  })

  it('rejects a bad email with an i18n key', () => {
    const result = signUpSchema.safeParse({ ...validSignUp, email: 'nope' })
    expect(result.error?.issues[0].message).toBe('auth.errors.emailInvalid')
  })

  it('rejects a short password with an i18n key', () => {
    const result = signUpSchema.safeParse({
      ...validSignUp,
      password: '1234567',
    })
    expect(result.error?.issues[0].message).toBe('auth.errors.passwordTooShort')
  })
})
