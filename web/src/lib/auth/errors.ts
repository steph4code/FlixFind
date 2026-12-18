// i18n keys, by Amplify error name. Never show raw AWS messages.
const ERROR_KEYS: Record<string, string> = {
  UsernameExistsException: 'signUp.errors.exists',
  InvalidPasswordException: 'signUp.errors.passwordPolicy',
  CodeMismatchException: 'signUp.errors.codeMismatch',
  ExpiredCodeException: 'signUp.errors.codeExpired',
  LimitExceededException: 'signUp.errors.tooManyAttempts',
  TooManyRequestsException: 'signUp.errors.tooManyAttempts',
  TooManyFailedAttemptsException: 'signUp.errors.tooManyAttempts',
  NetworkError: 'signUp.errors.network',
}

export const GENERIC_AUTH_ERROR_KEY = 'signUp.errors.generic'

/**
 * The i18n key for the message to show for an error thrown by Amplify Auth. `overrides` maps error
 * names to a different key for one screen, for example a wrong current password when changing it.
 */
export function authErrorKey(
  error: unknown,
  overrides: Record<string, string> = {},
): string {
  const name = error instanceof Error ? error.name : undefined
  return (
    (name && (overrides[name] ?? ERROR_KEYS[name])) || GENERIC_AUTH_ERROR_KEY
  )
}
