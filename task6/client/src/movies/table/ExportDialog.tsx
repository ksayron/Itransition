import { useEffect, useRef, useState } from 'react'
import { CircleAlert, CircleCheck, CircleDashed, Download, LoaderCircle } from 'lucide-react'
import { trailerUrl } from '@/catalogue/mediaUrls'
import type { Movie } from '@/catalogue/types'
import { Button } from '@/components/ui/button'

type Props = { films: Movie[]; page: string }
type Trailer = { title: string; video: Blob; seconds: number }
const icons = { done: CircleCheck, queued: CircleDashed, failed: CircleAlert, active: LoaderCircle }

async function createZip(trailers: Trailer[]) {
  const { default: JSZip } = await import('jszip')
  const zip = new JSZip()
  const names = new Set<string>()
  for (const { title, video } of trailers) {
    let base = title.replace(/[<>:"/\\|?*\x00-\x1f]/g, '_').trim().replace(/\.+$/, '') || 'Trailer'
    if (/^(con|prn|aux|nul|com\d|lpt\d)(\.|$)/i.test(base)) base = '_' + base
    let name = base
    for (let n = 2; names.has(name.toLowerCase()); n++) name = base + ' (' + n + ')'
    names.add(name.toLowerCase())
    zip.file(name + '.mp4', video)
  }
  return zip.generateAsync({ type: 'blob', compression: 'STORE' })
}

function clock(seconds: number) {
  return Math.floor(seconds / 60) + ':' + String(seconds % 60).padStart(2, '0')
}

export function ExportDialog({ films, page }: Props) {
  const dialog = useRef<HTMLDialogElement>(null)
  const [trailers, setTrailers] = useState<Trailer[] | null>(null)
  const [failed, setFailed] = useState(false)
  const [started, setStarted] = useState(0)
  const [elapsed, setElapsed] = useState(0)

  function start() {
    setStarted(Date.now())
    setFailed(false)
    setTrailers([])
    dialog.current!.showModal()
  }

  function close() {
    dialog.current!.close()
    setTrailers(null)
  }

  useEffect(() => {
    if (!trailers || failed) return
    const controller = new AbortController()
    const { signal } = controller
    const time = Date.now()
    setElapsed(0)
    const timer = setInterval(() => setElapsed(Math.floor((Date.now() - time) / 1000)), 1000)
    dialog.current?.querySelector('[aria-current]')?.scrollIntoView({ block: 'nearest' })

    async function prepare(done: Trailer[]) {
      const movie = films[done.length]
      if (movie) {
        const response = await fetch(trailerUrl(movie), { signal })
        if (!response.ok) throw new Error('Trailer unavailable')
        const video = await response.blob()
        if (!video.size || !video.type.startsWith('video/mp4')) throw new Error('Invalid trailer')
        if (!signal.aborted) setTrailers([...done, { title: movie.title, video, seconds: (Date.now() - time) / 1000 }])
        return
      }

      const archive = await createZip(done)
      if (signal.aborted) return
      const link = document.createElement('a')
      link.href = URL.createObjectURL(archive)
      link.download = 'trailers-page-' + page + '.zip'
      link.click()
      setTimeout(() => URL.revokeObjectURL(link.href), 1000)
      close()
    }

    prepare(trailers).catch(() => {
      if (!signal.aborted) setFailed(true)
    })
    return () => {
      clearInterval(timer)
      controller.abort()
    }
  }, [trailers, failed, films, page])

  const done = trailers?.length ?? 0
  const samples = trailers?.filter(t => t.seconds >= 1) ?? []
  const average = samples.reduce((sum, t) => sum + t.seconds, 0) / Math.max(1, samples.length)
  const remaining = Math.ceil(average * (films.length - done) - elapsed)

  return <>
    <Button variant="outline" aria-haspopup="dialog" onClick={start}><Download />Export ZIP</Button>
    <dialog ref={dialog} className="export-dialog" aria-labelledby="export-title"
      onCancel={event => { event.preventDefault(); close() }}>
      <div className="export-heading">
        <h2 id="export-title">Export trailers</h2>
        <span role="timer">{trailers && clock(Math.floor((Date.now() - started) / 1000))}</span>
      </div>
      <div role="status">Page {page} · {done} of {films.length} trailers ready</div>
      <progress value={done} max={films.length} aria-label="Trailers ready" />
      {failed ? <p role="alert">{done === films.length ? "Couldn't create the ZIP." : "Couldn't load the trailer."}</p>
        : <p>{done === films.length ? 'Creating ZIP…' : remaining > 0
          ? 'About ' + clock(remaining) + ' remaining' : 'Estimating time remaining…'}</p>}
      <ol>
        {[...films.map(f => f.title), 'ZIP archive'].map((title, i) => {
          const seconds = trailers?.[i]?.seconds
          const state = i < done ? 'done' : i > done ? 'queued' : failed ? 'failed' : 'active'
          const Icon = icons[state]
          return <li key={i} data-state={state} aria-current={i === done ? 'step' : undefined}>
            <Icon className={state === 'active' ? 'motion-safe:animate-spin' : undefined} />
            <span>{title}</span>
            <small>{seconds !== undefined ? 'Done · ' + (seconds < 1 ? '<1' : Math.round(seconds)) + 's'
              : i > done ? 'Queued' : failed ? 'Failed' : 'Preparing · ' + elapsed + 's'}</small>
          </li>
        })}
      </ol>
      <div className="export-actions">
        <Button variant="outline" onClick={close}>Cancel</Button>
        {failed && <Button onClick={() => setFailed(false)}>Retry</Button>}
      </div>
    </dialog>
  </>
}
