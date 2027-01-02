import { ChevronDown } from 'lucide-react'
import type { Movie } from '@/catalogue/types'
import { posterUrl } from '@/catalogue/mediaUrls'
import type { Selection } from '../Selection'
import { Trailer } from '../trailer/Trailer'
import { MovieDetails } from '../MovieDetails'

export function MovieRow({ movie, opened, toggle, playing, setPlaying }: { movie: Movie } & Selection) {
  const open = opened === movie.id
  const detailsId = 'details-' + movie.index
  const actors = movie.cast.join(', ')

  return <>
    <tr className="record" data-index={movie.index} data-open={open}
      onClick={() => toggle(movie.id)}>
      <td className="index">{movie.index}</td>
      <th scope="row">
        <div className="film">
          <img width="64" height="36" alt="" src={posterUrl(movie, true)} />
          <div>
            <span>{movie.title}</span>
            <span className="compact-meta">{movie.year} · {movie.genre}</span>
            <span className="compact-cast actors">{actors}</span>
          </div>
        </div>
      </th>
      <td className="actors">{actors}</td>
      <td>{movie.year}</td>
      <td><span className="genre">{movie.genre}</span></td>
      <td>
        <button className="expand" aria-label={movie.title} aria-expanded={open}
          aria-controls={open ? detailsId : undefined}>
          <ChevronDown />
        </button>
      </td>
    </tr>

    {open && (
      <tr id={detailsId}>
        <td colSpan={6}>
          <div className="expanded">
            <Trailer movie={movie} active={playing === movie.id}
              onPlay={() => setPlaying(movie.id)} onClose={() => setPlaying(null)} />
            <MovieDetails movie={movie} />
          </div>
        </td>
      </tr>
    )}
  </>
}
