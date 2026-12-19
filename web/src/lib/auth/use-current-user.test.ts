import { describe, expect, it } from 'vitest'
import { nameFromPayload, signInMethodFromPayload } from './use-current-user'

describe('signInMethodFromPayload', () => {
  it('is password for a Cognito user', () => {
    expect(
      signInMethodFromPayload({
        'cognito:username': 'abc-123',
        email: 'a@b.c',
      }),
    ).toBe('password')
  })

  it('is google when the token has an identities claim', () => {
    expect(
      signInMethodFromPayload({ identities: [{ providerName: 'Google' }] }),
    ).toBe('google')
  })

  it('is google when the username starts with Google_', () => {
    expect(signInMethodFromPayload({ 'cognito:username': 'Google_1234' })).toBe(
      'google',
    )
  })
})

describe('nameFromPayload', () => {
  it('uses the name claim', () => {
    expect(nameFromPayload({ name: ' Maya Lin ' })).toBe('Maya Lin')
  })

  it('falls back to given and family name', () => {
    expect(nameFromPayload({ given_name: 'Maya', family_name: 'Lin' })).toBe(
      'Maya Lin',
    )
    expect(nameFromPayload({ given_name: 'Maya' })).toBe('Maya')
  })

  it('is undefined when the token has no name', () => {
    expect(nameFromPayload({ email: 'a@b.c' })).toBeUndefined()
    expect(nameFromPayload({ name: '  ' })).toBeUndefined()
  })
})
