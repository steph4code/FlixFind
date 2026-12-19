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

const RETURN_TO_KEY = 'flixfind:after-social-sign-in'

/**
 * Remember where to go once the provider (Google) sends the person back, since the round trip loses
 * the page's state. Pass nothing to clear it, so an earlier choice never leaks into a later sign-in.
 */
export function rememberReturnTo(path?: string): void {
  if (path === undefined) sessionStorage.removeItem(RETURN_TO_KEY)
  else sessionStorage.setItem(RETURN_TO_KEY, path)
}

/** The remembered path (checked with safeRedirect), or undefined. Reading it forgets it. */
export function takeReturnTo(): string | undefined {
  const value = sessionStorage.getItem(RETURN_TO_KEY)
  sessionStorage.removeItem(RETURN_TO_KEY)
  return value === null ? undefined : safeRedirect(value)
}
