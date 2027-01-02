import { Heart, MessageSquare } from 'lucide-react'
import { Input } from '@/components/ui/input'
import { Slider } from '@/components/ui/slider'
import { mean } from '@/catalogue/settings'

type Props = {
  field: 'likes' | 'reviews'
  value: string
  fallback: string
  onChange: (value: string) => void
}

export function AverageControl({ field, value, fallback, onChange }: Props) {
  const label = 'Avg. ' + field
  const average = mean(value)
  const invalid = average === null

  return <div>
    <label htmlFor={field}>{field === 'likes' ? <Heart /> : <MessageSquare />}{label}</label>
    <div className="mean-box">
      <Slider min={0} max={10} step={0.1} aria-label={label}
        value={[Number(average ?? fallback)]}
        onValueChange={values => onChange(String(Array.isArray(values) ? values[0] : values))} />
      <Input id={field} inputMode="decimal" autoComplete="off" value={value}
        aria-invalid={invalid} aria-describedby={invalid ? 'settings-error' : undefined}
        onChange={event => onChange(event.target.value)} />
    </div>
  </div>
}
