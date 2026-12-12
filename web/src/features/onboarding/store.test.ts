import { beforeEach, describe, expect, it, vi } from 'vitest'
import { DEFAULT_DRAFT, DRAFT_STORAGE_KEY, useOnboardingStore } from './store'

beforeEach(() => {
  sessionStorage.clear()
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

  it('survives a reload', async () => {
    useOnboardingStore
      .getState()
      .setDraft({ moods: ['tense'], subtitles: 'english' })
    expect(sessionStorage.getItem(DRAFT_STORAGE_KEY)).not.toBeNull()
    expect(localStorage.getItem(DRAFT_STORAGE_KEY)).toBeNull()

    // A fresh module instance behaves like a page reload reading sessionStorage.
    vi.resetModules()
    const reloaded = await import('./store')
    expect(reloaded.useOnboardingStore.getState().draft).toEqual({
      moods: ['tense'],
      subtitles: 'english',
      notes: '',
    })
  })
})
