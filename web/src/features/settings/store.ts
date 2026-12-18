import { create } from 'zustand'

export type SaveStatus = 'idle' | 'saving' | 'saved' | 'error'

type SectionStatus = {
  status: SaveStatus
  /** Orders the reports: a higher number happened later. */
  order: number
  retry: () => void
}

type SaveStatusState = {
  sections: Record<string, SectionStatus>
  counter: number
  report: (section: string, status: SaveStatus, retry: () => void) => void
  clear: (section: string) => void
}

/**
 * What each section last said about its saving, so the header can show the latest of all of them.
 * This is UI state only. The saved values themselves stay in TanStack Query.
 */
export const useSaveStatusStore = create<SaveStatusState>()((set) => ({
  sections: {},
  counter: 0,
  report: (section, status, retry) =>
    set((state) => ({
      counter: state.counter + 1,
      sections: {
        ...state.sections,
        [section]: { status, retry, order: state.counter + 1 },
      },
    })),
  clear: (section) =>
    set((state) => ({
      sections: Object.fromEntries(
        Object.entries(state.sections).filter(([name]) => name !== section),
      ),
    })),
}))

/** The most recent report that is not "idle", or idle when nothing has been saved yet. */
export function latestStatus(
  sections: Record<string, SectionStatus>,
): Pick<SectionStatus, 'status' | 'retry'> {
  const latest = Object.values(sections)
    .filter((entry) => entry.status !== 'idle')
    .sort((a, b) => b.order - a.order)[0]
  return latest ?? { status: 'idle', retry: () => {} }
}
