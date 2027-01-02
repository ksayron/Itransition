import { Globe2 } from 'lucide-react'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import type { Catalogue } from '@/catalogue/types'

type Props = {
  locales: Catalogue['locales']
  locale: string
  onChange: (locale: string) => void
}

export function LocalizationControl({ locales, locale, onChange }: Props) {
  const label = locale === 'ru-RU' ? 'Локализация' : 'Localization'
  const items = locales.map(({ locale, label }) => ({ value: locale, label }))

  return <div>
    <label htmlFor="region">{label}</label>
    <Select items={items} value={locale} onValueChange={value => value && onChange(value)}>
      <SelectTrigger id="region" aria-label={label}>
        <Globe2 /><SelectValue />
      </SelectTrigger>
      <SelectContent alignItemWithTrigger={false}>
        {locales.map(({ locale, label }) => <SelectItem value={locale} key={locale}>{label}</SelectItem>)}
      </SelectContent>
    </Select>
  </div>
}
