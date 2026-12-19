import { useTranslation } from 'react-i18next'
import { Link } from '@/components/link'
import { Logo } from '@/components/logo'

/** The top bar for visitors: the logo, a link to the explainer on the home page, and a sign-in button. */
export function SiteHeader() {
  const { t } = useTranslation()

  return (
    <header className="border-b border-line">
      <div className="mx-auto flex max-w-6xl items-center justify-between gap-4 px-6 py-3">
        <Logo />
        <nav aria-label={t('siteHeader.nav')}>
          <ul className="flex items-center gap-2">
            <li>
              <Link
                to="/"
                hash="how-it-works"
                className="inline-flex min-h-touch items-center px-3 font-medium text-haze no-underline hover:text-white hover:underline"
              >
                {t('siteHeader.howItWorks')}
              </Link>
            </li>
            <li>
              <Link
                to="/sign-in"
                appearance="button"
                variant="secondary"
                size="header"
              >
                {t('siteHeader.signIn')}
              </Link>
            </li>
          </ul>
        </nav>
      </div>
    </header>
  )
}
