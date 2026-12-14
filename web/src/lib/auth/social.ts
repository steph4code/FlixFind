import { signInWithRedirect } from 'aws-amplify/auth'

export const SOCIAL_PROVIDERS = ['google'] as const
export type SocialProvider = (typeof SOCIAL_PROVIDERS)[number]

// Amplify's provider names, by our lower-case slug.
const AMPLIFY_PROVIDER = { google: 'Google' } as const

/** Send the person to the provider through Cognito. They come back to /auth/callback. */
export function signInWithSocial(provider: SocialProvider): Promise<void> {
  return signInWithRedirect({ provider: AMPLIFY_PROVIDER[provider] })
}
