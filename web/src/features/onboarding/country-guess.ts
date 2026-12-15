/**
 * Guess the person's country from their browser languages (for example "en-US" gives "US").
 * Returns the first region that is in `validCodes`, or null. No network call, nothing leaves the browser.
 */
export function guessCountry(
  languages: readonly string[],
  validCodes: ReadonlySet<string>,
): string | null {
  for (const tag of languages) {
    let region: string | undefined
    try {
      region = new Intl.Locale(tag).region
    } catch {
      continue // not a valid language tag
    }
    const code = region?.toUpperCase()
    if (code && validCodes.has(code)) return code
  }
  return null
}
