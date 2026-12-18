import { getRecommendationSettingsOptions } from '@/lib/api/generated/@tanstack/react-query.gen'

/** The signed-in person's subtitles choice and what recommendations may include. */
export const recommendationSettingsQueryOptions = () =>
  getRecommendationSettingsOptions()
