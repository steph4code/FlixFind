/**
 * One item chosen at random, or undefined when there are none. `random` returns a number from 0 up to (not
 * including) 1, like `Math.random`; tests pass their own so the choice is repeatable.
 */
export function pickRandom<T>(
  items: readonly T[],
  random: () => number = Math.random,
): T | undefined {
  if (items.length === 0) return undefined
  const index = Math.min(Math.floor(random() * items.length), items.length - 1)
  return items[index]
}
