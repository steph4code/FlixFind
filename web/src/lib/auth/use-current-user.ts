import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAuthSession, getCurrentUser, signOut } from 'aws-amplify/auth'
import { appUrlFor, type SIGN_OUT_RETURN_PATHS } from './config'

export const currentUserQueryKey = ['auth', 'current-user'] as const

export type SignInMethod = 'password' | 'google'

export type CurrentUser = {
  email?: string
  /** From the ID token's name claim; Google accounts have one, password accounts don't. */
  name?: string
  signInMethod?: SignInMethod
}

/** The person's display name from the ID token: `name`, else given and family name, else undefined. */
export function nameFromPayload(
  payload: Record<string, unknown>,
): string | undefined {
  const text = (value: unknown) =>
    typeof value === 'string' && value.trim() ? value.trim() : undefined
  return (
    text(payload.name) ??
    text(
      [text(payload.given_name), text(payload.family_name)]
        .filter(Boolean)
        .join(' '),
    )
  )
}

/**
 * How the person signs in, from their ID token. Google users arrive through the hosted UI, so the
 * token has an `identities` claim and a username like "Google_1234". Everyone else has a password.
 */
export function signInMethodFromPayload(
  payload: Record<string, unknown>,
): SignInMethod {
  const username = payload['cognito:username']
  const federated =
    payload.identities !== undefined ||
    (typeof username === 'string' && username.startsWith('Google_'))
  return federated ? 'google' : 'password'
}

/** Who is signed in, or null when nobody is. Amplify owns the session; this only reads it. */
async function loadCurrentUser(): Promise<CurrentUser | null> {
  try {
    await getCurrentUser()
  } catch {
    return null
  }
  try {
    // The ID token carries the email for both password and Google sign-in
    const { tokens } = await fetchAuthSession()
    const payload = tokens?.idToken?.payload
    const email = payload?.email
    return {
      email: typeof email === 'string' ? email : undefined,
      name: payload ? nameFromPayload(payload) : undefined,
      signInMethod: payload ? signInMethodFromPayload(payload) : undefined,
    }
  } catch {
    return {}
  }
}

export function useCurrentUser() {
  return useQuery({
    queryKey: currentUserQueryKey,
    queryFn: loadCurrentUser,
    staleTime: Infinity,
  })
}

export type SignOutOptions = {
  /** Where Google users land after the hosted sign-out. Defaults to the home page. */
  returnTo?: (typeof SIGN_OUT_RETURN_PATHS)[number]
}

export function useSignOut() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (options?: SignOutOptions) =>
      options?.returnTo
        ? signOut({
            global: false,
            oauth: { redirectUrl: appUrlFor(options.returnTo) },
          })
        : signOut(),
    onSuccess: () => {
      queryClient.setQueryData(currentUserQueryKey, null)
    },
  })
}
