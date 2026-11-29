import i18next from 'i18next'
import { initReactI18next } from 'react-i18next'
import enCommon from './locales/en/common.json'

export const defaultNS = 'common'

// Keep <html lang> in step with the active language (WCAG: set the page language).
function syncHtmlLang(language: string) {
  document.documentElement.lang = language
}

void i18next.use(initReactI18next).init({
  lng: 'en',
  fallbackLng: 'en',
  defaultNS,
  resources: { en: { common: enCommon } },
  interpolation: { escapeValue: false },
})

syncHtmlLang(i18next.language)
i18next.on('languageChanged', syncHtmlLang)

export default i18next
