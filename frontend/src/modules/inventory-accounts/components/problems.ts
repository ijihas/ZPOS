// Turns server field errors into the readable list of the "Unable to Post" dialog: "Line 2: Must be greater than zero."
import { useTranslation } from 'react-i18next'

export function useProblemText() {
  const { t } = useTranslation('inventory')
  return (field: string, message: string) => {
    const line = /^lines\[(\d+)\]\.(\w+)$/.exec(field)
    if (line) return t('problems.line', { line: Number(line[1]) + 1, message })
    const label = t(`problems.fields.${field}`, { defaultValue: '' })
    return label ? `${label}: ${message}` : message
  }
}
