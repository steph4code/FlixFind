import { posterUrl } from '@/lib/tmdb'

type TitlePosterProps = {
  posterPath: string | null
}

/** A small poster for a list row or a chip. Decorative: the title's name is always next to it. */
export function TitlePoster({ posterPath }: TitlePosterProps) {
  const url = posterUrl(posterPath, 'w185')
  return url ? (
    <img src={url} alt="" className="h-12 w-8 rounded-sm object-cover" />
  ) : (
    <span className="block h-12 w-8 rounded-sm bg-linear-to-b from-poster-indigo to-poster-indigo-deep" />
  )
}
