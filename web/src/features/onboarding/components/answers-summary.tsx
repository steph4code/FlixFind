import { Pencil } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Badge } from '@/components/badge'
import { Card, CardContent } from '@/components/card'
import { Link } from '@/components/link'
import { useMoods } from '../hooks/use-moods'
import { useOnboardingStore } from '../store'

/** Read-only recap of the saved draft, with a link back to the form to change it. */
export function AnswersSummary() {
  const { t } = useTranslation()
  const draft = useOnboardingStore((state) => state.draft)
  const moods = useMoods()

  const moodLabels = draft.moods.map(
    (slug) =>
      moods.data?.find((option) => option.value === slug)?.label ?? slug,
  )
  const answers = [
    ...moodLabels,
    t(`onboarding.subtitles.${draft.subtitles}`),
    ...(draft.notes.trim()
      ? [t('signUp.answers.note', { note: draft.notes.trim() })]
      : []),
  ]

  return (
    <Card className="gap-4 py-5">
      <CardContent className="flex flex-col gap-3">
        <div className="flex items-center justify-between gap-4">
          <h2 className="text-sm font-semibold text-white">
            {t('signUp.answers.title')}
          </h2>
          <Link
            to="/"
            aria-label={t('signUp.answers.editHint')}
            className="inline-flex min-h-touch items-center gap-1.5 text-sm font-medium underline"
          >
            <Pencil aria-hidden="true" className="size-3.5" />
            {t('signUp.answers.edit')}
          </Link>
        </div>
        <ul
          aria-label={t('signUp.answers.list')}
          className="flex flex-wrap gap-2"
        >
          {answers.map((answer, index) => (
            <li key={`${index}-${answer}`}>
              <Badge>{answer}</Badge>
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  )
}
