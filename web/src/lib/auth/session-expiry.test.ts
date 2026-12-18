import { QueryClient } from '@tanstack/react-query'
import type { AnyRouter } from '@tanstack/react-router'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { installSessionExpiry } from './session-expiry'

const mocks = vi.hoisted(() => ({
  signOut: vi.fn(),
  fns: [] as Array<(res: Response, req: Request) => Promise<Response>>,
}))
vi.mock('aws-amplify/auth', () => ({ signOut: mocks.signOut }))
vi.mock('../api/generated/client.gen', () => ({
  client: {
    interceptors: {
      response: {
        use: (fn: (res: Response, req: Request) => Promise<Response>) =>
          mocks.fns.push(fn),
        eject: vi.fn(),
      },
    },
  },
}))

function setup(pathname = '/picks') {
  const navigate = vi.fn().mockResolvedValue(undefined)
  const router = {
    state: { location: { pathname, href: `${pathname}?kind=tv` } },
    navigate,
  } as unknown as AnyRouter
  const queryClient = new QueryClient()
  queryClient.setQueryData(['x'], 1)
  installSessionExpiry(router, queryClient)
  return { navigate, queryClient, handle: mocks.fns[mocks.fns.length - 1] }
}

const request = (auth: boolean) =>
  new Request('http://x/api/account', {
    headers: auth ? { Authorization: 'Bearer t' } : {},
  })

describe('installSessionExpiry', () => {
  beforeEach(() => {
    mocks.fns.length = 0
    mocks.signOut.mockReset().mockResolvedValue(undefined)
  })

  it('signs out and sends people to sign in when the API turns down their token', async () => {
    const { navigate, queryClient, handle } = setup()
    const response = new Response(null, { status: 401 })

    await expect(handle(response, request(true))).resolves.toBe(response)

    expect(mocks.signOut).toHaveBeenCalled()
    expect(queryClient.getQueryData(['x'])).toBeUndefined()
    expect(navigate).toHaveBeenCalledWith({
      to: '/sign-in',
      search: { redirect: '/picks?kind=tv' },
      replace: true,
    })
  })

  it('ignores a 401 on a request that sent no token, other errors and the sign-in page', async () => {
    const a = setup()
    await a.handle(new Response(null, { status: 401 }), request(false))
    await a.handle(new Response(null, { status: 500 }), request(true))
    const b = setup('/sign-in')
    await b.handle(new Response(null, { status: 401 }), request(true))

    expect(mocks.signOut).not.toHaveBeenCalled()
    expect(a.navigate).not.toHaveBeenCalled()
    expect(b.navigate).not.toHaveBeenCalled()
  })
})
