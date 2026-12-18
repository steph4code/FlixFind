import { useTranslation } from 'react-i18next'
import { SETTINGS_SECTIONS } from '../sections'
import { PageSaveStatus } from './save-status'

/** Settings for a signed-in person: a nav of the sections, then one card for each. Everything saves as it changes. */
export function SettingsPage() {
  const { t } = useTranslation()

  return (
    <main className="mx-auto flex max-w-6xl flex-col gap-8 px-6 py-10">
      <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-2">
        <h1 className="text-4xl font-extrabold text-white sm:text-5xl">
          {t('settings.title')}
        </h1>
        <PageSaveStatus />
      </div>

      <div className="grid gap-8 lg:grid-cols-[14rem_minmax(0,1fr)] lg:gap-12">
        <nav
          aria-label={t('settings.nav')}
          className="lg:sticky lg:top-6 lg:self-start"
        >
          <ul className="flex gap-2 overflow-x-auto lg:flex-col lg:gap-1 lg:overflow-visible">
            {SETTINGS_SECTIONS.map(({ id, navKey }) => (
              <li key={id} className="shrink-0">
                <a
                  href={`#${id}`}
                  className="inline-flex min-h-touch items-center rounded-full px-4 text-haze no-underline hover:bg-ink-selected hover:text-white"
                >
                  {t(navKey)}
                </a>
              </li>
            ))}
          </ul>
        </nav>

        <div className="flex flex-col gap-6">
          {SETTINGS_SECTIONS.map(({ id, Section }) => (
            <Section key={id} />
          ))}
        </div>
      </div>
    </main>
  )
}
