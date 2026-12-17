import { Trans, useTranslation } from 'react-i18next'

/** The credits our data sources require wherever their data shows: JustWatch for where to watch, IMDb for ratings. */
export function PicksCredits() {
  const { t } = useTranslation()
  return (
    <footer className="flex flex-col gap-1 text-sm text-haze">
      <p>{t('picks.credits.justwatch')}</p>
      <p>
        <Trans
          i18nKey="picks.credits.imdb"
          components={{
            imdb: (
              <a
                href="https://www.imdb.com"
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
