import type { QueryClient } from '@tanstack/react-query'
import type { AnyRouter } from '@tanstack/react-router'
import { signOut } from 'aws-amplify/auth'
import { client } from '../api/generated/client.gen'

/**
 * Handle the API turning down a token it was given (expired, revoked or the account is gone). Retrying can't
 * help, so end the session here and send the person to sign in, returning them to this page afterwards.
 */
export function installSessionExpiry(
  router: AnyRouter,
  queryClient: QueryClient,
) {
  let handling = false

  const id = client.interceptors.response.use(async (response, request) => {
    // Only a 401 on a request that carried a token means the session is bad; anonymous calls never need one.
    const hadToken = request.headers.has('Authorization')
    if (response.status !== 401 || !hadToken || handling) return response

    handling = true
    try {
      const { pathname, href } = router.state.location
      if (pathname !== '/sign-in') {
        try {
          await signOut()
        } catch {
          // Nothing more to clear; carry on to the sign-in page.
        }
        queryClient.clear()
        await router.navigate({
          to: '/sign-in',
          search: { redirect: href },
          replace: true,
        })
      }
    } finally {
      handling = false
    }
    return response
  })

  return () => client.interceptors.response.eject(id)
}
