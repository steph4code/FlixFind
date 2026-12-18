import { describe, expect, it } from 'vitest'
import { authErrorKey } from './errors'

function named(name: string) {
  const error = new Error('raw AWS text')
  error.name = name
  return error
}

describe('authErrorKey', () => {
  it.each([
    ['UsernameExistsException', 'signUp.errors.exists'],
    ['InvalidPasswordException', 'signUp.errors.passwordPolicy'],
    ['CodeMismatchException', 'signUp.errors.codeMismatch'],
    ['ExpiredCodeException', 'signUp.errors.codeExpired'],
    ['LimitExceededException', 'signUp.errors.tooManyAttempts'],
    ['NetworkError', 'signUp.errors.network'],
  ])('maps %s', (name, key) => {
    expect(authErrorKey(named(name))).toBe(key)
  })

  it('falls back to a generic message', () => {
    expect(authErrorKey(named('SomethingNew'))).toBe('signUp.errors.generic')
    expect(authErrorKey('not an error')).toBe('signUp.errors.generic')
  })

  it('lets a screen override one error and keeps the rest', () => {
    const overrides = {
      NotAuthorizedException: 'settings.password.errors.wrongCurrent',
    }
    expect(authErrorKey(named('NotAuthorizedException'), overrides)).toBe(
      'settings.password.errors.wrongCurrent',
    )
    expect(authErrorKey(named('LimitExceededException'), overrides)).toBe(
      'signUp.errors.tooManyAttempts',
    )
    expect(authErrorKey(named('NotAuthorizedException'))).toBe(
      'signUp.errors.generic',
    )
  })
})
