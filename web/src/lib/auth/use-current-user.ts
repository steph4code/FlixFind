import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAuthSession, getCurrentUser, signOut } from 'aws-amplify/auth'

export const currentUserQueryKey = ['auth', 'current-user'] as const

export type CurrentUser = { email?: string }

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
    const email = tokens?.idToken?.payload.email
    return { email: typeof email === 'string' ? email : undefined }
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
