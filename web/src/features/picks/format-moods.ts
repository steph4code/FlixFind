/** "cozy and dark": the mood labels as one lowercase phrase, or an empty string when there are none. */
export function formatMoods(labels: readonly string[], language: string) {
  return new Intl.ListFormat(language, {
    style: 'long',
    type: 'conjunction',
  }).format(
    labels
      .map((label) => label.trim().toLocaleLowerCase(language))
      .filter(Boolean),
  )
}
