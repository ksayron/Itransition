import { useState } from 'react'
import type { FormEvent } from 'react'
import { ChevronLeft, ChevronRight } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'

export function Pagination({ page, go }: { page: string; go: (page: string) => void }) {
  const [value, setValue] = useState(page)
  const valid = /^\d+$/.test(value) && BigInt(value) > 0n
  const width = Math.min(Math.max(4, value.length + 3), 15) + 'ch'

  function submit(event: FormEvent) {
    event.preventDefault()
    if (valid) go(String(BigInt(value)))
  }

  return <nav aria-label="Pagination">
    <Button variant="outline" size="icon" aria-label="Previous page" disabled={page === '1'}
      onClick={() => go(String(BigInt(page) - 1n))}>
      <ChevronLeft />
    </Button>
    <form onSubmit={submit}>
      <label htmlFor="page">Page</label>
      <Input id="page" inputMode="numeric" value={value} aria-invalid={!valid}
        style={{ width }} onFocus={e => e.target.select()} onChange={e => setValue(e.target.value)}
        onBlur={() => setValue(page)} onKeyDown={event => {
          if (event.key === 'Escape') setValue(page)
        }} />
    </form>
    <Button variant="outline" size="icon" aria-label="Next page"
      onClick={() => go(String(BigInt(page) + 1n))}>
      <ChevronRight />
    </Button>
  </nav>
}
