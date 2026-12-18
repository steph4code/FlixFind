import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  autoSignIn,
  confirmSignUp,
  resendSignUpCode,
  signIn,
  signUp,
} from 'aws-amplify/auth'
import { currentUserQueryKey } from '@/lib/auth/use-current-user'
import type { SignInValues, SignUpValues } from '../schemas'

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

export type SignInResult = {
  /** "confirm" when the email was never confirmed: a new code has been sent. */
  status: 'signedIn' | 'confirm'
}

/** Sign in with email and password. An account that was never confirmed gets a fresh code instead. */
export function useSignIn() {
  const queryClient = useQueryClient()
  return useMutation<SignInResult, Error, SignInValues>({
    mutationFn: async ({ email, password }) => {
      try {
        const { isSignedIn, nextStep } = await signIn({
          username: email,
          password,
        })
        if (isSignedIn) return { status: 'signedIn' }
        if (nextStep.signInStep !== 'CONFIRM_SIGN_UP') {
          // A step we don't offer (for example a second factor), so don't pretend it worked.
          throw new Error(nextStep.signInStep)
        }
      } catch (error) {
        // Signed in already (for example in another tab): that's what they wanted.
        if (
          error instanceof Error &&
          error.name === 'UserAlreadyAuthenticatedException'
        )
          return { status: 'signedIn' }
        if (!(
          error instanceof Error && error.name === 'UserNotConfirmedException'
        ))
          throw error
      }
      await resendSignUpCode({ username: email })
      return { status: 'confirm' }
    },
    onSuccess: ({ status }) => {
      if (status === 'signedIn')
        void queryClient.invalidateQueries({ queryKey: currentUserQueryKey })
    },
  })
}
