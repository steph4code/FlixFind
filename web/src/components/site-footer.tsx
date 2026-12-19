import { Trans, useTranslation } from 'react-i18next'
import { Link } from '@/components/link'

const PAGES = [
  { to: '/about', key: 'about' },
  { to: '/privacy', key: 'privacy' },
  { to: '/terms', key: 'terms' },
  { to: '/contact', key: 'contact' },
] as const

const externalLink = {
  target: '_blank',
  rel: 'noopener noreferrer',
  className:
    'text-haze underline decoration-line-strong underline-offset-3 hover:text-white hover:decoration-current',
}

/**
 * The footer on every page: the page links, the credits TMDB, JustWatch and IMDb require (the only place they show),
 * and the copyright line.
 */
export function SiteFooter() {
  const { t } = useTranslation()

  return (
    <footer className="mt-8 border-t border-line">
      <div className="mx-auto flex max-w-6xl flex-col gap-6 px-6 py-8 text-sm text-haze">
        <div className="flex flex-wrap items-end justify-between gap-x-8 gap-y-6 text-[13px]">
          <div className="flex max-w-xl flex-col gap-1.5 leading-normal">
            <img
              src="/tmdb-logo.svg"
              alt={t('credits.tmdbLogoAlt')}
              className="mb-1.5 h-10 w-auto self-start"
            />
            <p>
              <Trans
                i18nKey="credits.tmdb"
                components={{
                  tmdb: (
                    <a href="https://www.themoviedb.org" {...externalLink} />
                  ),
                  sr: <span className="sr-only" />,
                }}
              />
            </p>
            <p>
              <Trans
                i18nKey="credits.justwatchLinked"
                components={{
                  justwatch: (
                    <a href="https://www.justwatch.com" {...externalLink} />
                  ),
                  sr: <span className="sr-only" />,
                }}
              />
            </p>
            <p>
              <Trans
                i18nKey="credits.imdb"
                components={{
                  imdb: <a href="https://www.imdb.com" {...externalLink} />,
                  sr: <span className="sr-only" />,
                }}
              />
            </p>
          </div>
          <div className="flex flex-col gap-3 sm:items-end">
            <nav aria-label={t('siteFooter.nav')}>
              <ul className="-mx-2 flex flex-wrap text-sm">
                {PAGES.map(({ to, key }) => (
                  <li key={key}>
                    <Link
                      to={to}
                      className="inline-flex min-h-touch items-center px-2 text-haze no-underline hover:text-white hover:underline"
                    >
                      {t(`siteFooter.${key}`)}
                    </Link>
                  </li>
                ))}
              </ul>
            </nav>
            <p className="whitespace-nowrap">
              {t('siteFooter.copyright', { year: new Date().getFullYear() })}
            </p>
          </div>
        </div>
      </div>
    </footer>
  )
}
