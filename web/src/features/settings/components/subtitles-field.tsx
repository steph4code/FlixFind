import { useTranslation } from 'react-i18next'
import { ToggleGroup } from '@/components/toggle-group'
import type { Subtitles } from '@/lib/api/generated/types.gen'

type SubtitlesFieldProps = {
  value: Subtitles
  onValueChange: (value: Subtitles) => void
  className?: string
  'aria-describedby'?: string
}

/** The subtitles choice as a segmented control: "Subtitles are fine" or "English-language only". */
export function SubtitlesField({
  value,
  onValueChange,
  className,
  'aria-describedby': describedBy,
}: SubtitlesFieldProps) {
  const { t } = useTranslation()
  return (
    <ToggleGroup
      type="single"
      variant="segmented"
      aria-label={t('settings.language.label')}
      aria-describedby={describedBy}
      options={[
        { value: 'any', label: t('settings.language.any') },
        { value: 'english', label: t('settings.language.english') },
      ]}
      value={value}
      onValueChange={onValueChange}
      className={className}
    />
  )
}
