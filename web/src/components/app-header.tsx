import { useTranslation } from 'react-i18next'
import { Link } from '@/components/link'
import { Logo } from '@/components/logo'

type AppHeaderProps = {
  /** The signed-in person's email, for the avatar's initial and its name. Without it the avatar shows a generic name. */
  email?: string
}

/** The top bar for signed-in pages: the logo, the page tabs and the person's avatar. */
export function AppHeader({ email }: AppHeaderProps) {
  const { t } = useTranslation()
  const initial = email?.trim().charAt(0).toLocaleUpperCase() || undefined
  const accountName = email
    ? t('appHeader.account', { email })
    : t('appHeader.accountUnknown')

  return (
    <header className="border-b border-line bg-ink-header">
      <div className="mx-auto flex max-w-6xl items-center justify-between gap-x-6 px-6 py-2">
        <Logo />
        <div className="flex items-center gap-3">
          <nav aria-label={t('appHeader.nav')}>
            <ul className="flex items-center gap-1">
              <li>
                <Link
                  to="/picks"
                  aria-current="page"
                  className="inline-flex min-h-touch items-center rounded-full bg-ink-deep px-4 font-semibold text-white hover:no-underline"
                >
                  {t('appHeader.picks')}
                </Link>
              </li>
            </ul>
          </nav>
          <span
            role="img"
            aria-label={accountName}
            title={accountName}
            className="inline-flex size-touch items-center justify-center rounded-full bg-lagoon text-lg font-bold text-white"
          >
            {initial ?? '·'}
          </span>
        </div>
      </div>
    </header>
  )
}
