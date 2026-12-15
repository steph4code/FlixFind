import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  autoSignIn,
  confirmSignUp,
  resendSignUpCode,
  signUp,
} from 'aws-amplify/auth'
import {
  getAccountQueryKey,
  getMyServicesQueryKey,
  savePreferencesMutation,
  saveMyServicesMutation,
} from '@/lib/api/generated/@tanstack/react-query.gen'
import { currentUserQueryKey } from '@/lib/auth/use-current-user'
import type { SignUpValues } from '../schemas'

export type SignUpResult = {
  /** True when Cognito needs the emailed code before the account can be used. */
  needsConfirmation: boolean
}

/** Create the account in Cognito. It emails a confirmation code. */
export function useSignUp() {
  const queryClient = useQueryClient()
  return useMutation<SignUpResult, Error, SignUpValues>({
    mutationFn: async ({ email, password }) => {
      const { nextStep } = await signUp({
        username: email,
        password,
        options: { userAttributes: { email }, autoSignIn: true },
      })
      return { needsConfirmation: nextStep.signUpStep !== 'DONE' }
    },
    // Without a code to confirm, the person is signed in already.
    onSuccess: ({ needsConfirmation }) => {
      if (!needsConfirmation)
        void queryClient.invalidateQueries({ queryKey: currentUserQueryKey })
    },
  })
}

type ConfirmArgs = { email: string; code: string }

/** Confirm the emailed code, then sign the person in. */
export function useConfirmSignUp() {
  const queryClient = useQueryClient()
  return useMutation<{ signedIn: boolean }, Error, ConfirmArgs>({
    mutationFn: async ({ email, code }) => {
      await confirmSignUp({ username: email, confirmationCode: code })
      try {
        const { isSignedIn } = await autoSignIn()
        return { signedIn: isSignedIn }
      } catch {
        // The email is confirmed even if automatic sign-in didn't work (for example
        // after a page refresh), so don't report this as a failed code.
        return { signedIn: false }
      }
    },
    // The header and account step read who is signed in from this query.
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: currentUserQueryKey }),
  })
}

/** Send a fresh confirmation code. */
export function useResendCode() {
  return useMutation<void, Error, { email: string }>({
    mutationFn: async ({ email }) => {
      await resendSignUpCode({ username: email })
    },
  })
}

/** Save the onboarding draft to the signed-in person's account. Replaces what was saved before, so repeating it is safe. */
export function useSavePreferences() {
  return useMutation(savePreferencesMutation())
}

/** Save the home country and streaming services. Replaces what was saved before, so repeating it is safe. */
export function useSaveServices() {
  const queryClient = useQueryClient()
  return useMutation({
    ...saveMyServicesMutation(),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: getMyServicesQueryKey() }),
        queryClient.invalidateQueries({ queryKey: getAccountQueryKey() }),
      ])
    },
  })
}
