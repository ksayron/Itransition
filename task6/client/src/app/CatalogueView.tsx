import { useCallback, useEffect, useState } from 'react'
import { ArrowUp, LayoutGrid, RotateCcw, Table2 } from 'lucide-react'
import { Button } from '@/components/ui/button'
import type { Catalogue, Settings } from '@/catalogue/types'
import { initial } from '@/catalogue/settings'
import { Toolbar } from '@/settings/Toolbar'
import { MovieTable } from '@/movies/table/MovieTable'
import { Gallery } from '@/movies/gallery/Gallery'

export function CatalogueView({ meta }: { meta: Catalogue }) {
  const [start] = useState(() => initial(meta))
  const [settings, setSettings] = useState(start.settings)
  const [page, setPage] = useState(start.page)
  const [gallery, setGallery] = useState(start.gallery)
  const [opened, setOpened] = useState<string | null>(null)
  const [playing, setPlaying] = useState<string | null>(null)
  const [reset, setReset] = useState(0)
  const [scrolled, setScrolled] = useState(false)

  useEffect(() => {
    const scroll = () => setScrolled(window.scrollY > 650)
    window.addEventListener('scroll', scroll)
    return () => window.removeEventListener('scroll', scroll)
  }, [])

  useEffect(() => {
    const params = new URLSearchParams(settings)
    if (gallery) params.set('view', 'gallery')
    else params.set('page', page)

    history.replaceState(null, '', '?' + params)
  }, [settings, gallery, page])

  const apply = useCallback((next: Settings) => {
    setSettings(next)
    setPage('1')
    window.scrollTo(0, 0)

    function keepFirstPageId(id: string | null) {
      if (!id) return null

      const [, locale, seed, index] = id.split('~')
      const sameCatalogue = locale === next.locale && seed === next.seed
      if (sameCatalogue && BigInt(index) <= meta.pageSize) return id
      return null
    }

    setOpened(keepFirstPageId)
    setPlaying(keepFirstPageId)
  }, [meta.pageSize])

  function go(number: string) {
    setPage(number)
    setOpened(null)
    setPlaying(null)
    window.scrollTo(0, 0)
  }

  function changeView(nextGallery: boolean) {
    setGallery(nextGallery)
    setPlaying(null)
  }

  function resetSettings() {
    apply(start.defaults)
    setReset(n => n + 1)
    setOpened(null)
    setPlaying(null)
  }

  function toggleDetails(id: string) {
    if (!gallery) setPlaying(null)
    setOpened(previous => previous === id ? null : id)
  }

  const selection = { opened, playing, setPlaying, toggle: toggleDetails }
  const galleryKey = settings.locale + ':' + settings.seed + ':' + reset

  return <>
    <main className="wrap">
      <div className="heading">
        <h1>Task 6</h1>
        <div className="views" role="group" aria-label="View">
          <Button variant="ghost" aria-pressed={!gallery} onClick={() => changeView(false)}>
            <Table2 />Table
          </Button>
          <Button variant="ghost" aria-pressed={gallery} onClick={() => changeView(true)}>
            <LayoutGrid />Gallery
          </Button>
        </div>
      </div>

      <div className="settings">
        <Toolbar key={reset} locales={meta.locales} settings={settings} onChange={apply} />
        <Button className="reset" variant="outline" aria-label="Reset settings"
          title="Reset settings" size="icon" onClick={resetSettings}>
          <RotateCcw />
        </Button>
      </div>

      <section id="movies" aria-label="Movies" lang={settings.locale}>
        {gallery
          ? <Gallery key={galleryKey} settings={settings} pageSize={meta.pageSize} {...selection} />
          : <MovieTable settings={settings} page={page} go={go} {...selection} />}
      </section>
    </main>

    {scrolled && (
      <Button className="back-top" aria-label="Back to top" size="icon"
        onClick={() => window.scrollTo(0, 0)}>
        <ArrowUp />
      </Button>
    )}
  </>
}
