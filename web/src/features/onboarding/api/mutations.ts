import { useMutation } from '@tanstack/react-query'
import {
  autoSignIn,
  confirmSignUp,
  resendSignUpCode,
  signUp,
} from 'aws-amplify/auth'
import { savePreferencesMutation } from '@/lib/api/generated/@tanstack/react-query.gen'
import type { SignUpValues } from '../schemas'

export type SignUpResult = {
  /** True when Cognito needs the emailed code before the account can be used. */
  needsConfirmation: boolean
}

/** Create the account in Cognito. It emails a confirmation code. */
export function useSignUp() {
  return useMutation<SignUpResult, Error, SignUpValues>({
    mutationFn: async ({ email, password }) => {
      const { nextStep } = await signUp({
        username: email,
        password,
        options: { userAttributes: { email }, autoSignIn: true },
      })
      return { needsConfirmation: nextStep.signUpStep !== 'DONE' }
    },
  })
}

type ConfirmArgs = { email: string; code: string }

/** Confirm the emailed code, then sign the person in. */
export function useConfirmSignUp() {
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
