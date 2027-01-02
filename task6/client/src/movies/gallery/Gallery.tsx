import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { useQueries } from '@tanstack/react-query'
import { useWindowVirtualizer } from '@tanstack/react-virtual'
import { movies } from '@/catalogue/api'
import type { MoviePage, Settings } from '@/catalogue/types'
import { MovieCard } from './MovieCard'
import { Failure, Loading } from '../Feedback'
import type { Selection } from '../Selection'

type Props = Selection & { settings: Settings; pageSize: number }

export function Gallery({ settings, pageSize, ...selection }: Props) {
  const container = useRef<HTMLDivElement>(null)
  const [layout, setLayout] = useState({ columns: 1, top: 0 })
  const [pages, setPages] = useState(1)
  const previousPages = useRef(new Map<string, MoviePage>())
  const { columns, top } = layout
  const rowCount = Math.ceil(pages * pageSize / columns)
  const virtualizer = useWindowVirtualizer({
    count: rowCount, overscan: 2, scrollMargin: top,
    estimateSize: () => columns === 1 ? 390 : 370,
  })

  useLayoutEffect(() => {
    const node = container.current!
    const observer = new ResizeObserver(() => {
      const width = node.clientWidth
      const next = { columns: width >= 960 ? 3 : width >= 600 ? 2 : 1, top: node.offsetTop }
      setLayout(old => old.top === next.top && old.columns === next.columns ? old : next)
    })
    observer.observe(node)
    observer.observe(document.body)
    return () => observer.disconnect()
  }, [])
  useLayoutEffect(() => { virtualizer.measure() }, [columns, virtualizer])

  const rows = virtualizer.getVirtualItems()
  const firstPage = Math.floor((rows[0]?.index ?? 0) * columns / pageSize)
  const lastVisibleMovie = ((rows.at(-1)?.index ?? 0) + 1) * columns
  const firstVisibleMovie = (rows[0]?.index ?? 0) * columns + 1
  const activeId = selection.playing
  const setPlaying = selection.setPlaying
  useEffect(() => {
    if (!activeId || !rows.length) return
    const index = BigInt(activeId.split('~')[3])
    if (index < BigInt(firstVisibleMovie) || index > BigInt(lastVisibleMovie)) setPlaying(null)
  }, [activeId, setPlaying, firstVisibleMovie, lastVisibleMovie, rows.length])
  const lastPage = Math.min(pages - 1, Math.floor((lastVisibleMovie - 1) / pageSize))
  const results = useQueries({
    queries: Array.from({ length: lastPage - firstPage + 1 }, (_, i) => {
      const page = String(firstPage + i + 1)
      return { ...movies(settings, page), placeholderData: previousPages.current.get(page) }
    }),
  })
  useEffect(() => {
    const visible = new Map<string, MoviePage>()
    results.forEach((result, i) => {
      if (result.data) visible.set(String(firstPage + i + 1), result.data)
    })
    previousPages.current = visible
  }, [results, firstPage])
  const ready = results.every(q => q.isSuccess)
  const nearEnd = rows.at(-1)?.index === rowCount - 1
  useEffect(() => {
    if (nearEnd && ready) setPages(pages + 1)
  }, [nearEnd, ready, pages])

  return <div ref={container} className="gallery" style={{ height: virtualizer.getTotalSize() }}>
    {rows.map(row => (
      <div className="gallery-row" key={row.key} ref={virtualizer.measureElement} data-index={row.index}
        style={{ transform: 'translateY(' + (row.start - top) + 'px)', gridTemplateColumns: 'repeat(' + columns + ', minmax(0, 1fr))' }}>
        {Array.from({ length: columns }, (_, column) => {
          const index = row.index * columns + column
          if (index >= pages * pageSize) return null
          const query = results[Math.floor(index / pageSize) - firstPage]
          const movie = query?.data?.movies[index % pageSize]
          if (movie) return <MovieCard key={movie.id} movie={movie} {...selection} />
          if (index % pageSize === 0 || (row === rows[0] && !column)) {
            return <div key={index} className="pending-card">
              {query?.isError ? <Failure retry={query.refetch} /> : <Loading />}
            </div>
          }
          return <div key={index} className="pending-card" aria-hidden="true" />
        })}
      </div>
    ))}
  </div>
}
