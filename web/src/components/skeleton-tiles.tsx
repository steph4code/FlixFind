import { cn } from '@/lib/utils'

type SkeletonTilesProps = {
  /** How many tiles to show. */
  count?: number
  /** How many start filled (and stay filled when motion is reduced). */
  filled?: number
  className?: string
}

/**
 * A row of portrait tiles standing in for results that are on their way: marigold when filled, dashed when empty.
 * They fill and empty in turn, and with reduced motion they hold still. Decorative, so it is hidden from screen
 * readers: put the status text next to it.
 */
export function SkeletonTiles({
  count = 10,
  filled = 4,
  className,
}: SkeletonTilesProps) {
  return (
    <div
      aria-hidden="true"
      className={cn('flex justify-center gap-3', className)}
    >
      {Array.from({ length: count }, (_, index) => (
        <span
          key={index}
          data-testid="skeleton-tile"
          // The delay is per-tile data, so it is the one inline style.
          style={{ animationDelay: `${index * 0.3}s` }}
          className={cn(
            'h-16 w-10 rounded-lg border border-dashed animate-tile-fill motion-reduce:animate-none sm:h-[60px] sm:w-[42px] md:h-[68px] md:w-11',
            index < filled
              ? 'border-marigold bg-marigold'
              : 'border-line-strong bg-transparent',
          )}
        />
      ))}
    </div>
  )
}
