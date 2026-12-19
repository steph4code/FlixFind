import { useTranslation } from 'react-i18next'
import { InfoPage } from './info-page'

/** Draft terms page. The wording is a placeholder until the real terms are written. */
export function TermsPage() {
  const { t } = useTranslation()
  return (
    <InfoPage title={t('pages.terms.title')} intro={t('pages.terms.intro')}>
      <p>{t('pages.terms.use')}</p>
    </InfoPage>
  )
}
