/** Where people go after signing in when nothing says otherwise. */
export const DEFAULT_AFTER_SIGN_IN = '/'

/**
 * The page to return to after signing in, taken from the `redirect` search param. Only paths on this site
 * are allowed (so a crafted link can't send someone elsewhere), and never the sign-in page itself.
 */
export function safeRedirect(value: unknown): string {
  if (typeof value !== 'string') return DEFAULT_AFTER_SIGN_IN
  const isLocalPath =
    value.startsWith('/') && !value.startsWith('//') && !value.includes('\\')
  const isSignIn = value === '/sign-in' || value.startsWith('/sign-in?')
  return isLocalPath && !isSignIn ? value : DEFAULT_AFTER_SIGN_IN
}
