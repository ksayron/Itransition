import { useEffect, useRef, useState } from 'react'
import { ChevronLeft, ChevronRight } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { get } from '@/catalogue/api'
import { mean, validSeed } from '@/catalogue/settings'
import type { Catalogue, Settings } from '@/catalogue/types'
import { LocalizationControl } from './LocalizationControl'
import { SeedControl } from './SeedControl'
import { AverageControl } from './AverageControl'

type Props = {
  locales: Catalogue['locales']
  settings: Settings
  onChange: (next: Settings) => void
}

export function Toolbar({ locales, settings, onChange }: Props) {
  const [draft, setDraft] = useState(settings)
  const [rolling, setRolling] = useState(false)
  const [failed, setFailed] = useState(false)
  const request = useRef<AbortController | null>(null)
  const strip = useRef<HTMLDivElement>(null)
  const [atEnd, setAtEnd] = useState(false)

  const badSeed = !validSeed(draft.seed)
  const badMean = mean(draft.likes) === null || mean(draft.reviews) === null

  useEffect(() => () => request.current?.abort(), [])

  useEffect(() => {
    if (badSeed || badMean) return

    const next = {
      ...draft,
      seed: String(BigInt(draft.seed)),
      likes: mean(draft.likes)!,
      reviews: mean(draft.reviews)!,
    }

    const unchanged = (Object.keys(next) as (keyof Settings)[]).every(key => next[key] === settings[key])
    if (unchanged) return

    const timer = setTimeout(() => onChange(next), 220)
    return () => clearTimeout(timer)
  }, [draft, settings, onChange, badSeed, badMean])

  function update(key: keyof Settings, value: string) {
    if (key === 'seed') {
      request.current?.abort()
      setRolling(false)
      setFailed(false)
    }

    setDraft(old => ({ ...old, [key]: value }))
  }

  async function roll() {
    const controller = new AbortController()
    request.current = controller
    setRolling(true)
    setFailed(false)

    try {
      const result = await get<{ seed: string }>('/api/seed', controller.signal)
      if (!controller.signal.aborted) update('seed', result.seed)
    } catch {
      if (!controller.signal.aborted) {
        setFailed(true)
        setRolling(false)
      }
    }
  }

  function scrollControls() {
    const element = strip.current!
    const fields = Array.from(element.querySelectorAll<HTMLElement>('.controls > div'))
    const firstOffset = fields[0].offsetLeft
    const next = fields.find(field => field.offsetLeft - firstOffset > element.scrollLeft + 10)

    if (atEnd || !next) element.scrollLeft = 0
    else element.scrollLeft = next.offsetLeft - firstOffset
  }

  return <>
    <div className="toolbar-scroll" ref={strip}
      onScroll={({ currentTarget: el }) => setAtEnd(el.scrollWidth - el.scrollLeft - el.clientWidth < 8)}>
      <div className="controls" role="group" aria-label="Generator settings">
        <LocalizationControl locales={locales} locale={draft.locale}
          onChange={value => update('locale', value)} />
        <SeedControl seed={draft.seed} invalid={badSeed} rolling={rolling}
          onChange={value => update('seed', value)} onRoll={roll} />

        {(['likes', 'reviews'] as const).map(field => (
          <AverageControl key={field} field={field} value={draft[field]}
            fallback={settings[field]} onChange={value => update(field, value)} />
        ))}
      </div>
    </div>

    <Button className="scroll-controls" variant="outline" size="icon"
      aria-label={atEnd ? 'First settings' : 'More settings'} onClick={scrollControls}>
      {atEnd ? <ChevronLeft /> : <ChevronRight />}
    </Button>

    {(badSeed || badMean || failed) && (
      <div role="alert" id="settings-error">
        {badSeed && <p>Enter a whole seed from 0 to 18446744073709551615.</p>}
        {badMean && <p>Enter an average from 0 to 10. Decimals are allowed.</p>}
        {failed && <p>Couldn't generate a seed. Try the dice again.</p>}
      </div>
    )}
  </>
}
