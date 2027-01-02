import { ChevronDown } from 'lucide-react'
import type { Movie } from '@/catalogue/types'
import type { Selection } from '../Selection'
import { Trailer } from '../trailer/Trailer'
import { MovieDetails } from '../MovieDetails'

export function MovieCard({ movie, opened, toggle, playing, setPlaying }: { movie: Movie } & Selection) {
  const open = opened === movie.id
  return <article data-index={movie.index}>
    <Trailer movie={movie} active={playing === movie.id}
      onPlay={() => setPlaying(movie.id)} onClose={() => setPlaying(null)} />
    <button className="card-button" onClick={() => toggle(movie.id)} aria-expanded={open}
      aria-label={movie.title} aria-controls={open ? 'details-' + movie.index : undefined}>
      <span className="card-title"><span className="index">#{movie.index}</span>{movie.title}<ChevronDown /></span>
      <span className="card-meta">{movie.year} · {movie.genre}</span>
      <span className="actors">{movie.cast.join(', ')}</span>
    </button>
    {open && <div id={'details-' + movie.index}><MovieDetails movie={movie} /></div>}
  </article>
}
