import { useActiveFilters, useOnboardingStore } from '../../onboarding'
import { buildSearchFilters, type SearchFilters } from '../search-filters'
import { useTonightStore } from '../tonight-store'

/** The hard filters for this search, from tonight's answers, this session's filters and the subtitles choice. */
export function useSearchFilters(): SearchFilters {
  const kind = useTonightStore((s) => s.kind)
  const viewer = useTonightStore((s) => s.viewer)
  const filters = useActiveFilters()
  const subtitles = useOnboardingStore((s) => s.draft.subtitles)

  return buildSearchFilters({ tonight: { kind, viewer }, filters, subtitles })
}
