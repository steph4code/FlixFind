import { useNavigate, useLocation } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { Link } from '@/components/link'
import { Logo } from '@/components/logo'
import { useCurrentUser, useSignOut } from '@/lib/auth/use-current-user'

const navLinkStyles =
  'inline-flex min-h-touch items-center rounded-full px-4 text-white no-underline hover:text-white hover:underline hover:decoration-marigold hover:underline-offset-8'
// The current page: marigold underline, like the design's tab bar.
const currentStyles =
  'font-semibold underline decoration-marigold decoration-2 underline-offset-8'

/**
 * The top bar for signed-in pages: the logo, the page links, the person's avatar and a sign-out button.
 * It reads who is signed in itself, so a page only has to render it.
 */
export function AppHeader() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const pathname = useLocation({ select: (location) => location.pathname })
  const { data: user } = useCurrentUser()
  const signOut = useSignOut()
  const email = user?.email
  const initial = email?.trim().charAt(0).toLocaleUpperCase() || undefined
  const accountName = email
    ? t('appHeader.account', { email })
    : t('appHeader.accountUnknown')

  return (
    <header className="border-b border-line bg-ink-header">
      <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-x-6 gap-y-1 px-6 py-2">
        <Logo />
        <div className="flex flex-wrap items-center gap-3">
          <nav aria-label={t('appHeader.nav')}>
            <ul className="flex flex-wrap items-center gap-1">
              <li>
                <Link
                  to="/"
                  activeOptions={{ exact: true }}
                  className={navLinkStyles}
                  activeProps={{ className: currentStyles }}
                >
                  {t('appHeader.home')}
                </Link>
              </li>
              <li>
                <Link
                  to="/onboarding/taste"
                  className={navLinkStyles}
                  activeProps={{ className: currentStyles }}
                >
                  {t('appHeader.taste')}
                </Link>
              </li>
              <li>
                <Link
                  to="/watchlist"
                  className={navLinkStyles}
                  activeProps={{ className: currentStyles }}
                >
                  {t('appHeader.watchlist')}
                </Link>
              </li>
              <li>
                <Link
                  to="/settings"
                  className={navLinkStyles}
                  activeProps={{ className: currentStyles }}
                >
                  {t('appHeader.settings')}
                </Link>
              </li>
              {pathname === '/picks' && (
                <li>
                  <Link
                    to="/picks"
                    aria-current="page"
                    className="inline-flex min-h-touch items-center rounded-full bg-ink-deep px-4 font-semibold text-white hover:no-underline"
                  >
                    {t('appHeader.picks')}
                  </Link>
                </li>
              )}
            </ul>
          </nav>
          <div className="flex items-center gap-1">
            <span
              role="img"
              aria-label={accountName}
              title={accountName}
              className="inline-flex size-touch items-center justify-center rounded-full bg-lagoon text-lg font-bold text-white"
            >
              {initial ?? '·'}
            </span>
            <Button
              variant="ghost"
              size="header"
              disabled={signOut.isPending}
              onClick={() =>
                signOut.mutate(undefined, {
                  onSuccess: () => void navigate({ to: '/' }),
                })
              }
            >
              {t('appHeader.signOut')}
            </Button>
          </div>
        </div>
      </div>
    </header>
  )
}
