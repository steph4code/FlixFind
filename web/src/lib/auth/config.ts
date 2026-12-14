import { Amplify } from 'aws-amplify'

function requireEnv(name: keyof ImportMetaEnv): string {
  const value = import.meta.env[name]
  if (!value) {
    throw new Error(
      `Missing ${name}. Copy web/.env.example to web/.env.local and fill it in.`,
    )
  }
  return value
}

/** Configure Amplify Auth for our Cognito user pool. Call once at app start, before rendering. */
export function configureAuth(): void {
  const appUrl = requireEnv('VITE_APP_URL').replace(/\/$/, '')
  Amplify.configure({
    Auth: {
      Cognito: {
        userPoolId: requireEnv('VITE_COGNITO_USER_POOL_ID'),
        userPoolClientId: requireEnv('VITE_COGNITO_CLIENT_ID'),
        loginWith: {
          oauth: {
            domain: requireEnv('VITE_COGNITO_DOMAIN'),
            scopes: ['openid', 'email', 'profile'],
            redirectSignIn: [`${appUrl}/auth/callback`],
            redirectSignOut: [`${appUrl}/`],
            responseType: 'code',
          },
        },
      },
    },
  })
}
