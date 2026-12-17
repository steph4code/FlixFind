import { useTranslation } from 'react-i18next'
import { Button } from '@/components/button'
import { Link } from '@/components/link'

type EmptyWatchlistProps =
  | {
      /** Nothing is saved. */
      variant: 'empty'
    }
  | {
      /** Titles are saved, but the filters hide them all. */
      variant: 'filtered'
      onClear: () => void
    }

/** What shows instead of the list: a way to start saving, or a way to undo the filters. */
export function EmptyWatchlist(props: EmptyWatchlistProps) {
  const { t } = useTranslation()
  const key =
    props.variant === 'empty' ? 'watchlist.empty' : 'watchlist.noMatch'

  return (
    <section className="flex flex-col items-start gap-3 rounded-card border border-line bg-ink-raised p-8">
      <h2 className="text-2xl font-bold text-white">{t(`${key}.title`)}</h2>
      <p className="text-haze">{t(`${key}.body`)}</p>
      {props.variant === 'empty' ? (
        <Link to="/" appearance="button">
          {t('watchlist.empty.action')}
        </Link>
      ) : (
        <Button type="button" variant="secondary" onClick={props.onClear}>
          {t('watchlist.noMatch.action')}
        </Button>
      )}
    </section>
  )
}
