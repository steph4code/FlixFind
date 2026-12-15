import { beforeEach, describe, expect, it, vi } from 'vitest'
import { requireOnboardingSession } from './guards'
import { DEFAULT_DRAFT, useOnboardingStore } from './store'

const mocks = vi.hoisted(() => ({ getAccessToken: vi.fn() }))
vi.mock('@/lib/auth/token', () => ({ getAccessToken: mocks.getAccessToken }))

describe('requireOnboardingSession', () => {
  beforeEach(() => {
    useOnboardingStore.setState({ draft: DEFAULT_DRAFT })
    mocks.getAccessToken.mockReset()
  })

  it('sends people without answers to the homepage', async () => {
    mocks.getAccessToken.mockResolvedValue('token')

    await expect(requireOnboardingSession()).rejects.toMatchObject({
      options: { to: '/' },
    })
  })

  it('sends people without a session to the account step', async () => {
    useOnboardingStore.setState({
      draft: { ...DEFAULT_DRAFT, moods: ['cozy'] },
    })
    mocks.getAccessToken.mockResolvedValue(undefined)

    await expect(requireOnboardingSession()).rejects.toMatchObject({
      options: { to: '/onboarding/account' },
    })
  })

  it('lets signed-in people with answers through', async () => {
    useOnboardingStore.setState({
      draft: { ...DEFAULT_DRAFT, moods: ['cozy'] },
    })
    mocks.getAccessToken.mockResolvedValue('token')

    await expect(requireOnboardingSession()).resolves.toBeUndefined()
  })
})
