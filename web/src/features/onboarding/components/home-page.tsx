import { useTranslation } from 'react-i18next'
import { FindPicksForm } from './find-picks-form'

export function HomePage() {
  const { t } = useTranslation()
  return (
    <main className="mx-auto grid max-w-6xl gap-12 px-6 py-12 lg:grid-cols-2 lg:items-start lg:py-16">
      <div>
        <h1 className="text-5xl leading-[1.05] font-extrabold tracking-tight text-white sm:text-6xl lg:text-7xl">
          {t('home.headline')}
        </h1>
        <p className="mt-6 max-w-md text-lg text-haze">{t('home.intro')}</p>
      </div>
      <FindPicksForm />
    </main>
  )
}
