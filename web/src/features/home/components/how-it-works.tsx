import { useTranslation } from 'react-i18next'

const STEPS = ['mood', 'picks', 'stream'] as const

/** Three short steps that explain the site. The "How it works" link in the top bar scrolls here. */
export function HowItWorks() {
  const { t } = useTranslation()

  return (
    <section
      id="how-it-works"
      aria-labelledby="how-it-works-heading"
      className="scroll-mt-8"
    >
      <h2
        id="how-it-works-heading"
        className="text-3xl font-extrabold tracking-tight text-white sm:text-4xl"
      >
        {t('home.how.title')}
      </h2>
      <ol className="mt-10 grid gap-8 md:grid-cols-3">
        {STEPS.map((step, i) => (
          <li
            key={step}
            className="group flex flex-col gap-2 border-t-2 border-track pt-5 transition-colors hover:border-marigold motion-reduce:transition-none"
          >
            <span className="text-sm font-bold text-haze transition-colors group-hover:text-marigold motion-reduce:transition-none">
              {String(i + 1).padStart(2, '0')}
            </span>
            <h3 className="text-xl font-semibold text-white">
              {t(`home.how.${step}.title`)}
            </h3>
            <p className="text-lg text-haze">{t(`home.how.${step}.body`)}</p>
          </li>
        ))}
      </ol>
    </section>
  )
}
