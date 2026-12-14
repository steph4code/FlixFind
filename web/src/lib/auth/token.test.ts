import { fetchAuthSession } from 'aws-amplify/auth'
import { describe, expect, it, vi } from 'vitest'
import { getAccessToken } from './token'

vi.mock('aws-amplify/auth', () => ({ fetchAuthSession: vi.fn() }))

describe('getAccessToken', () => {
  it('returns the access token as a string', async () => {
    vi.mocked(fetchAuthSession).mockResolvedValue({
      tokens: { accessToken: { toString: () => 'jwt' } },
    } as never)
    expect(await getAccessToken()).toBe('jwt')
  })

  it('returns undefined when signed out', async () => {
    vi.mocked(fetchAuthSession).mockResolvedValue({} as never)
    expect(await getAccessToken()).toBeUndefined()
  })

  it('returns undefined when the session cannot be read', async () => {
    vi.mocked(fetchAuthSession).mockRejectedValue(new Error('nope'))
    expect(await getAccessToken()).toBeUndefined()
  })
})
