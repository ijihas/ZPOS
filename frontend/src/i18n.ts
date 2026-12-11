// i18next setup: en/ar resources, persisted language choice and <html dir/lang> sync for RTL.
import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import arDashboard from '@/locales/ar/dashboard.json'
import enDashboard from '@/locales/en/dashboard.json'

export const LANGUAGES = ['en', 'ar'] as const
export type Language = (typeof LANGUAGES)[number]

const STORAGE_KEY = 'possaas.language'

const isLanguage = (value: unknown): value is Language => LANGUAGES.includes(value as Language)

function readStoredLanguage(): Language | null {
  try {
    const value = localStorage.getItem(STORAGE_KEY)
    return isLanguage(value) ? value : null
  } catch {
    return null
  }
}

function storeLanguage(language: Language) {
  try {
    localStorage.setItem(STORAGE_KEY, language)
  } catch {
    // Storage can be unavailable (private mode, quota); the choice then lasts for this session only.
  }
}

// ?lang=ar in the URL wins (handy for links and screenshots), then the saved choice, then English.
const fromUrl = new URLSearchParams(window.location.search).get('lang')
const initial: Language = isLanguage(fromUrl) ? fromUrl : (readStoredLanguage() ?? 'en')

export const isRtl = (language: string) => language === 'ar'

function applyDocumentLanguage(language: string) {
  document.documentElement.lang = language
  document.documentElement.dir = isRtl(language) ? 'rtl' : 'ltr'
}

void i18n.use(initReactI18next).init({
  resources: {
    en: { dashboard: enDashboard },
    ar: { dashboard: arDashboard },
  },
  lng: initial,
  fallbackLng: 'en',
  defaultNS: 'dashboard',
  interpolation: { escapeValue: false },
})

applyDocumentLanguage(initial)
i18n.on('languageChanged', (language) => {
  applyDocumentLanguage(language)
  if (isLanguage(language)) storeLanguage(language)
})

export default i18n
