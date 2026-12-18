import type { ComponentType } from 'react'
import { AccountSection } from './components/account-section'
import { LanguageSection } from './components/language-section'
import { RatingsSection } from './components/ratings-section'
import { RecommendationsSection } from './components/recommendations-section'
import { WarningsSection } from './components/warnings-section'
import { WhereSection } from './components/where-section'

type SettingsSectionEntry = {
  /** The anchor id the section renders, which the nav links to. */
  id: string
  /** The i18n key for the nav link's text. */
  navKey: string
  Section: ComponentType
}

/**
 * The sections of the settings page, top to bottom. The page and its nav both read this list, so a
 * new section (such as Recommendations or Account) is one more entry here.
 */
export const SETTINGS_SECTIONS: readonly SettingsSectionEntry[] = [
  { id: 'where', navKey: 'settings.where.nav', Section: WhereSection },
  { id: 'language', navKey: 'settings.language.nav', Section: LanguageSection },
  { id: 'ratings', navKey: 'settings.ratings.nav', Section: RatingsSection },
  {
    id: 'warnings',
    navKey: 'settings.warnings.nav',
    Section: WarningsSection,
  },
  {
    id: 'recommendations',
    navKey: 'settings.recommendations.nav',
    Section: RecommendationsSection,
  },
  { id: 'account', navKey: 'settings.account.nav', Section: AccountSection },
]
