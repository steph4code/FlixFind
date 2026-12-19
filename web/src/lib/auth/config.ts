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

/** Where people land after the hosted sign-out when nothing says otherwise: the home page. */
export const DEFAULT_SIGN_OUT_PATH = '/'

/** Pages other than the home page that a sign-out may return to. Each must also be an allowed sign-out URL on the Cognito app client. */
export const SIGN_OUT_RETURN_PATHS = ['/onboarding/account'] as const

/** A full URL on this site for a path, built from VITE_APP_URL. */
export function appUrlFor(path: string): string {
  return `${requireEnv('VITE_APP_URL').replace(/\/$/, '')}${path}`
}

/** Configure Amplify Auth for our Cognito user pool. Call once at app start, before rendering. */
export function configureAuth(): void {
  Amplify.configure({
    Auth: {
      Cognito: {
        userPoolId: requireEnv('VITE_COGNITO_USER_POOL_ID'),
        userPoolClientId: requireEnv('VITE_COGNITO_CLIENT_ID'),
        loginWith: {
          oauth: {
            domain: requireEnv('VITE_COGNITO_DOMAIN'),
            // aws.cognito.signin.user.admin lets Google users change or delete their account too. The
            // app client in Cognito must allow it as well, or sign-in fails with invalid_scope.
            scopes: [
              'openid',
              'email',
              'profile',
              'aws.cognito.signin.user.admin',
            ],
            redirectSignIn: [appUrlFor('/auth/callback')],
            redirectSignOut: [
              DEFAULT_SIGN_OUT_PATH,
              ...SIGN_OUT_RETURN_PATHS,
            ].map(appUrlFor),
            responseType: 'code',
          },
        },
      },
    },
  })
}
