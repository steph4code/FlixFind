/** The two-letter region in a browser language tag ("en-US" gives "US"), or undefined when the tag names none. */
export function regionFromLocale(locale: string | undefined) {
  try {
    return locale ? new Intl.Locale(locale).maximize().region : undefined
  } catch {
    return undefined
  }
}
