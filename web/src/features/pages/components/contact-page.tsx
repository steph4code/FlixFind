import { useTranslation } from 'react-i18next'
import { InfoPage } from './info-page'

/** How to reach us. */
export function ContactPage() {
  const { t } = useTranslation()
  const email = t('pages.contact.email')
  return (
    <InfoPage title={t('pages.contact.title')} intro={t('pages.contact.intro')}>
      <p>
        {t('pages.contact.emailLabel')}{' '}
        <a href={`mailto:${email}`} className="underline underline-offset-4">
          {email}
        </a>
      </p>
    </InfoPage>
  )
}
