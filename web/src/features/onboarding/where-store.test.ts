import { beforeEach, describe, expect, it, vi } from 'vitest'
import { DEFAULT_WHERE, useWhereStore, WHERE_STORAGE_KEY } from './where-store'

beforeEach(() => {
  sessionStorage.clear()
  useWhereStore.setState(DEFAULT_WHERE)
})

const pick = () => {
  const { homeCountry, serviceIds, countryGuessed } = useWhereStore.getState()
  return { homeCountry, serviceIds, countryGuessed }
}

describe('useWhereStore', () => {
  it('starts empty', () => {
    expect(pick()).toEqual(DEFAULT_WHERE)
  })

  it('setWhere merges a partial patch', () => {
    useWhereStore.getState().setWhere({ homeCountry: 'US' })
    useWhereStore.getState().setWhere({ serviceIds: [1, 2] })
    expect(pick()).toEqual({
      homeCountry: 'US',
      serviceIds: [1, 2],
      countryGuessed: false,
    })
  })

  it('clearWhere resets to the default', () => {
    useWhereStore
      .getState()
      .setWhere({ homeCountry: 'GB', serviceIds: [3], countryGuessed: true })
    useWhereStore.getState().clearWhere()
    expect(pick()).toEqual(DEFAULT_WHERE)
  })

  it('survives a reload', async () => {
    useWhereStore.getState().setWhere({ homeCountry: 'CA', serviceIds: [7] })
    expect(sessionStorage.getItem(WHERE_STORAGE_KEY)).not.toBeNull()
    expect(localStorage.getItem(WHERE_STORAGE_KEY)).toBeNull()

    vi.resetModules()
    const reloaded = await import('./where-store')
    expect(reloaded.useWhereStore.getState().homeCountry).toBe('CA')
    expect(reloaded.useWhereStore.getState().serviceIds).toEqual([7])
  })
})
