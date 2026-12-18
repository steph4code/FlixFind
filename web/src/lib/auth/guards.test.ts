import { beforeEach, describe, expect, it, vi } from 'vitest'
import { requireSignedIn } from './guards'

const mocks = vi.hoisted(() => ({ getAccessToken: vi.fn() }))
vi.mock('./token', () => ({ getAccessToken: mocks.getAccessToken }))

describe('requireSignedIn', () => {
  beforeEach(() => {
    mocks.getAccessToken.mockReset()
  })

  it('sends people without a session to the sign-in page', async () => {
    mocks.getAccessToken.mockResolvedValue(undefined)

    await expect(requireSignedIn()).rejects.toMatchObject({
      options: { to: '/sign-in' },
    })
  })

  it('remembers where they were headed so sign-in can send them back', async () => {
    mocks.getAccessToken.mockResolvedValue(undefined)

    await expect(
      requireSignedIn({ location: { href: '/watchlist?x=1' } }),
    ).rejects.toMatchObject({
      options: { to: '/sign-in', search: { redirect: '/watchlist?x=1' } },
    })
  })

  it('lets signed-in people through', async () => {
    mocks.getAccessToken.mockResolvedValue('token')

    await expect(requireSignedIn()).resolves.toBeUndefined()
  })
})
