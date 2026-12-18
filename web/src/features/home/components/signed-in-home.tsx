import { AppHeader } from '@/components/app-header'
import { HomeHero } from './home-hero'
import { PairingsRow } from './pairings-row'

/** The home page for someone who is signed in: the greeting and mood picker, then the "if you like" pairs. */
export function SignedInHome() {
  return (
    <>
      <AppHeader />
      <main className="mx-auto flex max-w-6xl flex-col gap-16 px-6 py-10 lg:py-14">
        <HomeHero />
        <PairingsRow />
      </main>
    </>
  )
}
