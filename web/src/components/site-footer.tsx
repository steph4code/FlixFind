import { Trans } from 'react-i18next'

/** The footer on every page. It carries the credit TMDB requires for its titles, posters and descriptions. */
export function SiteFooter() {
  return (
    <footer className="mx-auto max-w-6xl px-6 py-8 text-sm text-haze">
      <p>
        <Trans
          i18nKey="credits.tmdb"
          components={{
            tmdb: (
              <a
                href="https://www.themoviedb.org"
                target="_blank"
                rel="noopener noreferrer"
                className="underline underline-offset-4"
              />
            ),
            sr: <span className="sr-only" />,
          }}
        />
      </p>
    </footer>
  )
}
