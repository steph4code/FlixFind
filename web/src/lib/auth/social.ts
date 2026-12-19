import { signInWithRedirect } from 'aws-amplify/auth'

export const SOCIAL_PROVIDERS = ['google'] as const
export type SocialProvider = (typeof SOCIAL_PROVIDERS)[number]

// Amplify's provider names, by our lower-case slug.
const AMPLIFY_PROVIDER = { google: 'Google' } as const

/**
 * Send the person to the provider through Cognito. They come back to /auth/callback. Asking the
 * provider to show its account chooser means "Use a different account" really lets them pick one,
 * instead of the provider silently reusing the account the browser is already signed in to.
 */
export function signInWithSocial(provider: SocialProvider): Promise<void> {
  return signInWithRedirect({
    provider: AMPLIFY_PROVIDER[provider],
    options: { prompt: 'SELECT_ACCOUNT' },
  })
}
