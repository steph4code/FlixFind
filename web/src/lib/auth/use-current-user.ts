import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAuthSession, getCurrentUser, signOut } from 'aws-amplify/auth'

export const currentUserQueryKey = ['auth', 'current-user'] as const

export type SignInMethod = 'password' | 'google'

export type CurrentUser = { email?: string; signInMethod?: SignInMethod }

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

export function useSignOut() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => signOut(),
    onSuccess: () => {
      queryClient.setQueryData(currentUserQueryKey, null)
    },
  })
}
