import { LoaderCircle } from 'lucide-react'
import { Button } from '@/components/ui/button'

export function Loading() {
  return <div className="feedback" role="status"><LoaderCircle className="animate-spin" /> Loading movies…</div>
}

export function Failure({ retry }: { retry: () => void }) {
  return <div className="feedback" role="alert">Couldn’t load movies.
    <Button variant="outline" onClick={retry}>Try again</Button>
  </div>
}
