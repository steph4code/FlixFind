import { beforeEach, describe, expect, it, vi } from 'vitest'
import { DEFAULT_DRAFT, DRAFT_STORAGE_KEY, useOnboardingStore } from './store'

beforeEach(() => {
  localStorage.clear()
  useOnboardingStore.setState({ draft: DEFAULT_DRAFT })
})

describe('useOnboardingStore', () => {
  it('starts with the default draft', () => {
    expect(useOnboardingStore.getState().draft).toEqual(DEFAULT_DRAFT)
  })

  it('setDraft merges a partial patch', () => {
    useOnboardingStore.getState().setDraft({ moods: ['cozy', 'dark'] })
    useOnboardingStore.getState().setDraft({ notes: 'Like Succession' })
    expect(useOnboardingStore.getState().draft).toEqual({
      moods: ['cozy', 'dark'],
      subtitles: 'any',
      notes: 'Like Succession',
    })
  })

  it('clearDraft resets to the default', () => {
    useOnboardingStore
      .getState()
      .setDraft({ moods: ['epic'], subtitles: 'english' })
    useOnboardingStore.getState().clearDraft()
    expect(useOnboardingStore.getState().draft).toEqual(DEFAULT_DRAFT)
  })

  it('keepOnlyMoods drops moods that are no longer offered and keeps the rest in order', () => {
    useOnboardingStore
      .getState()
      .setDraft({ moods: ['cozy', 'retired', 'epic'] })
    useOnboardingStore.getState().keepOnlyMoods(['epic', 'cozy', 'dark'])
    expect(useOnboardingStore.getState().draft.moods).toEqual(['cozy', 'epic'])
  })

  it('keepOnlyMoods leaves the state untouched when nothing is dropped', () => {
    useOnboardingStore.getState().setDraft({ moods: ['cozy'] })
    const before = useOnboardingStore.getState()
    before.keepOnlyMoods(['cozy', 'dark'])
    expect(useOnboardingStore.getState()).toBe(before)
  })

  it('survives a reload', async () => {
    useOnboardingStore
      .getState()
      .setDraft({ moods: ['tense'], subtitles: 'english' })
    expect(localStorage.getItem(DRAFT_STORAGE_KEY)).not.toBeNull()

    // A fresh module instance behaves like a page reload reading localStorage.
    vi.resetModules()
    const reloaded = await import('./store')
    expect(reloaded.useOnboardingStore.getState().draft).toEqual({
      moods: ['tense'],
      subtitles: 'english',
      notes: '',
    })
  })
})
