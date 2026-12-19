import { useTranslation } from 'react-i18next'
import { InfoPage } from './info-page'

/** What FlixFind is. The credits its data sources require are in the site footer. */
export function AboutPage() {
  const { t } = useTranslation()
  return (
    <InfoPage title={t('pages.about.title')} intro={t('pages.about.intro')}>
      <p>{t('pages.about.how')}</p>
      <p>{t('pages.about.free')}</p>
    </InfoPage>
  )
}
