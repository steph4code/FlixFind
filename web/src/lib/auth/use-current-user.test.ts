import { describe, expect, it } from 'vitest'
import { signInMethodFromPayload } from './use-current-user'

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
