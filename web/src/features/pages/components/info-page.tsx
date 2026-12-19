import type { ReactNode } from 'react'
import { SiteHeader } from '@/components/site-header'

type InfoPageProps = {
  title: string
  /** The opening line under the title. */
  intro: string
  children?: ReactNode
}

/** The frame of a plain information page: the visitor top bar, a title, an intro and readable paragraphs. */
export function InfoPage({ title, intro, children }: InfoPageProps) {
  return (
    <>
      <SiteHeader />
      <main className="mx-auto flex max-w-3xl flex-col gap-6 px-6 py-12 text-lg text-haze lg:py-20">
        <h1 className="text-4xl font-extrabold tracking-tight text-white sm:text-5xl">
          {title}
        </h1>
        <p className="text-xl text-white">{intro}</p>
        {children}
      </main>
    </>
  )
}
