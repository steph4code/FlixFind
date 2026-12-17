import { cn } from '@/lib/utils'

type GlobeLoaderProps = {
  className?: string
}

/**
 * A globe with a play button at its centre, for "finding your picks" screens. A lavender arc with a marigold dot
 * orbits the globe; with reduced motion it stands still. Decorative, so it is hidden from screen readers:
 * put the status text next to it.
 */
export function GlobeLoader({ className }: GlobeLoaderProps) {
  return (
    <svg
      viewBox="0 0 100 100"
      aria-hidden="true"
      focusable="false"
      className={cn('size-40 fill-none', className)}
    >
      {/* Ring, equator and the curved parallels */}
      <circle
        cx="50"
        cy="50"
        r="40"
        className="stroke-white"
        strokeWidth="2.4"
      />
      <g className="stroke-white" strokeWidth="2.4" strokeLinecap="round">
        <path d="M10 50H31M69 50H90" />
        <path d="M19.5 31.5Q29 36 37.5 37M80.5 31.5Q71 36 62.5 37" />
        <path d="M19.5 68.5Q29 64 37.5 63M80.5 68.5Q71 64 62.5 63" />
      </g>

      {/* The orbiting arc and dot turn together around the globe's centre */}
      <g
        data-testid="globe-orbit"
        className="origin-center animate-globe-orbit [transform-box:view-box] motion-reduce:animate-none"
      >
        <g className="stroke-haze" strokeWidth="1.6" strokeLinecap="round">
          <path d="M31.7 14.4Q29.5 30 33 43" />
          <path d="M45.3 68.8Q58 82 68.3 85.3" />
        </g>
        <circle
          cx="31.7"
          cy="14.4"
          r="3.4"
          className="fill-marigold stroke-none"
        />
      </g>

      {/* Centre: dark disc with the play triangle */}
      <circle
        cx="50"
        cy="50"
        r="18.5"
        className="fill-ink stroke-ink-selected"
        strokeWidth="1.6"
      />
      <path
        d="M45 41.5L58.5 50L45 58.5Z"
        className="fill-marigold stroke-none"
      />
    </svg>
  )
}
