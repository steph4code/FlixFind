import { useFiltersStore } from './filters-store'
import { useOnboardingStore } from './store'
import { useWhereStore } from './where-store'

/** Forget everything the onboarding steps keep in the browser. Used when an account is deleted. */
export function resetOnboardingState() {
  useOnboardingStore.getState().clearDraft()
  useWhereStore.getState().clearWhere()
  useFiltersStore.getState().clearFilters()
}
