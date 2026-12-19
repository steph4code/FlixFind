import { useTranslation } from 'react-i18next'
import { InfoPage } from './info-page'

/** Draft privacy page. The wording is a placeholder until the real policy is written. */
export function PrivacyPage() {
  const { t } = useTranslation()
  return (
    <InfoPage title={t('pages.privacy.title')} intro={t('pages.privacy.intro')}>
      <p>{t('pages.privacy.collect')}</p>
      <p>{t('pages.privacy.delete')}</p>
    </InfoPage>
  )
}
