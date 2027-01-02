import { Dices, LoaderCircle } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'

type Props = {
  seed: string
  invalid: boolean
  rolling: boolean
  onChange: (value: string) => void
  onRoll: () => void
}

export function SeedControl({ seed, invalid, rolling, onChange, onRoll }: Props) {
  return <div>
    <label htmlFor="seed">Seed</label>
    <div className="seed-box">
      <Input id="seed" inputMode="numeric" autoComplete="off" value={seed}
        aria-invalid={invalid} aria-describedby={invalid ? 'settings-error' : undefined}
        onChange={event => onChange(event.target.value)} />
      <Button size="icon" aria-label="Random seed" title="Random seed" disabled={rolling}
        onClick={onRoll}>
        {rolling ? <LoaderCircle className="animate-spin" /> : <Dices />}
      </Button>
    </div>
  </div>
}
